using System.Collections.Generic;
using UnityEngine;

public enum AttackKind { Melee, Ranged, Heavy }

public class CombatDirector : MonoBehaviour {
    public static CombatDirector Instance { get; private set; }

    [Header("Who can join the fight")]
    [Tooltip("Only enemies within this distance of the player can get a turn (drawn as a circle around the player).")]
    [SerializeField] float _engageRadius = 9f;
    [Tooltip("Enemies off screen never get a turn (no attacks you can't see).")]
    [SerializeField] bool _mustBeOnScreen = true;
    [Tooltip("How far inside the screen edge an enemy must be (0.05 = 5% of the screen).")]
    [SerializeField] float _screenMargin = 0.05f;

    [Header("Turns")]
    [Tooltip("How many melee enemies may attack at the same time.")]
    [SerializeField] int _maxMelee = 1;
    [Tooltip("How many ranged enemies may attack at the same time.")]
    [SerializeField] int _maxRanged = 1;
    [Tooltip("Pause after a turn ends before the next enemy of that pool may start.")]
    [SerializeField] float _gapAfterTurn = 0.35f;
    [Tooltip("After a HEAVY attacker (swiper) finishes, nobody may start an attack for this long.")]
    [SerializeField] float _gapAfterHeavy = 0.85f;
    [Tooltip("Safety: a turn is taken back after this long, in case an enemy never gives it back.")]
    [SerializeField] float _maxTurnTime = 8f;
    [Tooltip("An enemy only gets a turn if nothing (another enemy, a wall) is between it and you.")]
    [SerializeField] bool _needClearPath = true;

    [Header("Breath window")]
    [Tooltip("After this many attacks in a row (any enemy), everyone holds off so you can hit back.")]
    [SerializeField] int _attacksBeforeBreath = 3;
    [Tooltip("How long nobody may start an attack during the breath window.")]
    [SerializeField] float _breathTime = 1.5f;
    [Tooltip("If no attack has finished for this long, the count starts over (a natural pause already happened).")]
    [SerializeField] float _pressureResetTime = 2.5f;

    [Header("Mercy (reads your HP and stamina)")]
    [Tooltip("Below this fraction of max HP you count as 'low health' (0.35 = 35%).")]
    [Range(0, 1)][SerializeField] float _lowHealthBelow = 0.35f;
    [Tooltip("At low health the breath window comes after this many attacks instead.")]
    [SerializeField] int _lowHealthAttacksBeforeBreath = 2;
    [Tooltip("Extra breath seconds at low health.")]
    [SerializeField] float _lowHealthExtraBreath = 1f;
    [Tooltip("Extra breath seconds when you have no full stamina pip left (can't dash).")]
    [SerializeField] float _noStaminaExtraBreath = 0.5f;

    [Header("Waiting ring (melee)")]
    [Tooltip("Waiting melee enemies spread out on a ring around you. Max degrees between two neighbours: smaller = they gather on one side instead of surrounding you.")]
    [SerializeField] float _ringSpacing = 70f;
    [Tooltip("How fast (degrees per second) the ring slowly turns, so waiting enemies stalk around you. 0 = no circling.")]
    [SerializeField] float _orbitSpeed = 12f;
    [Tooltip("The ring changes direction every X to Y seconds (random), so the circling doesn't look mechanical.")]
    [SerializeField] Vector2 _orbitFlipTime = new Vector2(3f, 6f);

    [Header("Who goes next (score)")]
    [Tooltip("Points per second an enemy has been waiting. Higher = fairer rotation.")]
    [SerializeField] float _waitWeight = 1.5f;
    [Tooltip("Points lost per unit of distance. Higher = closest enemy goes first.")]
    [SerializeField] float _distanceWeight = 1f;

    [Header("Debug")]
    [Tooltip("Read only: who has a turn right now.")]
    [SerializeField] List<string> _currentTurns = new List<string>();
    [Tooltip("Read only: attacks in a row so far / seconds of breath window left.")]
    [SerializeField] int _attacksInARow;
    [SerializeField] float _breathLeft;

    class Pool {
        public readonly Dictionary<EnemyBase, float> holders = new Dictionary<EnemyBase, float>();
        public float nextFreeTime;
    }

    readonly Pool _melee = new Pool(), _ranged = new Pool(), _heavy = new Pool();
    bool _heavyWaiting;
    readonly Dictionary<EnemyBase, float> _waitingSince = new Dictionary<EnemyBase, float>();
    readonly List<EnemyBase> _requests = new List<EnemyBase>();
    readonly List<EnemyBase> _tmp = new List<EnemyBase>();
    Transform _player;
    Health _playerHealth;
    Stamina _playerStamina;
    float _breathUntil;
    float _lastAttackEnd = -999f;
    bool _revoking;
    float _pendingBreath;

    public static bool InBreath => Instance != null && (Instance._pendingBreath > 0f || Time.time < Instance._breathUntil);

    readonly Dictionary<EnemyBase, float> _ringJoin = new Dictionary<EnemyBase, float>();
    readonly List<EnemyBase> _ringOrder = new List<EnemyBase>();
    readonly Dictionary<EnemyBase, float> _slotAngle = new Dictionary<EnemyBase, float>();
    readonly Dictionary<EnemyBase, Vector2> _slotPos = new Dictionary<EnemyBase, Vector2>();
    float _ringAngle;
    int _ringCount;
    float _orbitDir = 1f;
    float _nextFlip;
    float _sortRef;
    Vector2 _sortPos;
    System.Comparison<EnemyBase> _byAngle;

    void Awake() {
        Instance = this;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) {
            _player = pc.transform;
            _playerHealth = pc.GetComponentInChildren<Health>();
            _playerStamina = pc.GetComponentInChildren<Stamina>();
        }
    }

    bool PlayerLowHealth => _playerHealth != null && _playerHealth.Current <= _playerHealth.Max * _lowHealthBelow;
    bool PlayerNoStamina => _playerStamina != null && _playerStamina.Current < 1f;

    void CountAttack() {
        if (Time.time - _lastAttackEnd > _pressureResetTime) _attacksInARow = 0;
        _lastAttackEnd = Time.time;
        _attacksInARow++;
        int limit = PlayerLowHealth ? _lowHealthAttacksBeforeBreath : _attacksBeforeBreath;
        if (_attacksInARow < limit) return;
        float t = _breathTime;
        if (PlayerLowHealth) t += _lowHealthExtraBreath;
        if (PlayerNoStamina) t += _noStaminaExtraBreath;
        _pendingBreath = t;
        _attacksInARow = 0;

        _tmp.Clear();
        foreach (var e in _melee.holders.Keys) _tmp.Add(e);
        foreach (var e in _ranged.holders.Keys) _tmp.Add(e);
        _revoking = true;
        foreach (var e in _tmp) if (e != null) e.CancelTurnIfNotStarted();
        _revoking = false;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    Pool PoolOf(AttackKind k) => k == AttackKind.Melee ? _melee : k == AttackKind.Ranged ? _ranged : _heavy;
    int MaxOf(AttackKind k) => k == AttackKind.Melee ? _maxMelee : k == AttackKind.Ranged ? _maxRanged : 1;

    public static bool RequestTurn(EnemyBase e) => Instance == null || Instance.Request(e);
    public static void EndTurn(EnemyBase e) { if (Instance != null) Instance.Release(e); }
    public static bool HasTurn(EnemyBase e) => Instance == null || Instance.PoolOf(e.Kind).holders.ContainsKey(e);
    public static bool IsAttacking(EnemyBase e) => Instance != null && Instance.PoolOf(e.Kind).holders.ContainsKey(e);

    public static Vector2 WaitSpot(EnemyBase e, Vector2 playerPos, float radius) {
        Vector2 from = (Vector2)e.transform.position - playerPos;
        Vector2 fallback = playerPos + (from.sqrMagnitude > 0.0001f ? from.normalized : Vector2.right) * radius;
        if (Instance == null) return fallback;
        Instance._ringJoin[e] = radius;
        return Instance._slotAngle.TryGetValue(e, out float a) ? playerPos + Dir(a) * radius : fallback;
    }

    bool Request(EnemyBase e) {
        if (PoolOf(e.Kind).holders.ContainsKey(e)) return true;
        if (!_waitingSince.ContainsKey(e)) _waitingSince[e] = Time.time;
        if (!_requests.Contains(e)) _requests.Add(e);
        return false;
    }

    void Release(EnemyBase e) {
        if (e == null) return;
        var p = PoolOf(e.Kind);
        if (p.holders.Remove(e)) {
            p.nextFreeTime = Time.time + _gapAfterTurn;
            if (!_revoking) CountAttack();
            if (e.Kind == AttackKind.Heavy) {
                float t = Time.time + _gapAfterHeavy;
                _melee.nextFreeTime = Mathf.Max(_melee.nextFreeTime, t);
                _ranged.nextFreeTime = Mathf.Max(_ranged.nextFreeTime, t);
                _heavy.nextFreeTime = Mathf.Max(_heavy.nextFreeTime, t);
            }
        }
        _waitingSince.Remove(e);
    }

    void LateUpdate() {
        Cleanup(_melee);
        Cleanup(_ranged);
        Cleanup(_heavy);

        _heavyWaiting = false;
        foreach (var e in _requests)
            if (e != null && e.Kind == AttackKind.Heavy && CanAttack(e)) { _heavyWaiting = true; break; }

        if (_pendingBreath > 0f && _melee.holders.Count == 0 && _ranged.holders.Count == 0 && _heavy.holders.Count == 0) {
            _breathUntil = Time.time + _pendingBreath;
            _pendingBreath = 0f;
        }
        bool breathing = _pendingBreath > 0f || Time.time < _breathUntil;
        if (!breathing) {
            if (_heavy.holders.Count == 0 && !_heavyWaiting) {
                Grant(AttackKind.Melee);
                Grant(AttackKind.Ranged);
            }
            if (_melee.holders.Count == 0 && _ranged.holders.Count == 0) Grant(AttackKind.Heavy);
        }
        _breathLeft = Mathf.Max(0f, _breathUntil - Time.time);
        _requests.Clear();
        UpdateRing();

        _currentTurns.Clear();
        foreach (var e in _melee.holders.Keys) _currentTurns.Add("Melee: " + e.name);
        foreach (var e in _ranged.holders.Keys) _currentTurns.Add("Ranged: " + e.name);
        foreach (var e in _heavy.holders.Keys) _currentTurns.Add("HEAVY: " + e.name);
        if (_heavyWaiting && _heavy.holders.Count == 0) _currentTurns.Add("(heavy waiting: no new turns)");
        if (breathing) _currentTurns.Add("(BREATH WINDOW)");
    }

    void Cleanup(Pool p) {
        _tmp.Clear();
        foreach (var kv in p.holders)
            if (kv.Key == null || !kv.Key.isActiveAndEnabled || Time.time - kv.Value > _maxTurnTime) _tmp.Add(kv.Key);
        foreach (var e in _tmp) { p.holders.Remove(e); p.nextFreeTime = Time.time + _gapAfterTurn; }
    }

    void Grant(AttackKind kind) {
        var p = PoolOf(kind);
        if (p.holders.Count >= MaxOf(kind) || Time.time < p.nextFreeTime) return;

        EnemyBase best = null;
        float bestScore = float.MinValue;
        foreach (var e in _requests) {
            if (e == null || e.Kind != kind || !CanAttack(e)) continue;
            float waited = Time.time - _waitingSince[e];
            float dist = _player != null ? Vector2.Distance(e.transform.position, _player.position) : 0f;
            float score = waited * _waitWeight - dist * _distanceWeight;
            if (score > bestScore) { bestScore = score; best = e; }
        }
        if (best == null) return;
        p.holders[best] = Time.time;
        _waitingSince.Remove(best);
    }

    void UpdateRing() {
        _slotAngle.Clear();
        _slotPos.Clear();
        int n = _ringJoin.Count;
        if (n == 0 || _player == null) { _ringJoin.Clear(); _ringCount = 0; return; }
        Vector2 p = _player.position;
        _sortPos = p;
        float step = Mathf.Min(360f / n, _ringSpacing);

        _ringOrder.Clear();
        _ringOrder.AddRange(_ringJoin.Keys);
        if (_byAngle == null) _byAngle = (a, b) => Mathf.DeltaAngle(_sortRef, AngleOf(a, _sortPos)).CompareTo(Mathf.DeltaAngle(_sortRef, AngleOf(b, _sortPos)));

        if (n != _ringCount) {
            Vector2 sum = Vector2.zero;
            foreach (var e in _ringOrder) sum += Dir(AngleOf(e, p));
            _sortRef = sum.sqrMagnitude > 0.0001f ? Mathf.Atan2(sum.y, sum.x) * Mathf.Rad2Deg : _ringAngle;
            _ringOrder.Sort(_byAngle);
            Vector2 fit = Vector2.zero;
            for (int i = 0; i < n; i++) fit += Dir(AngleOf(_ringOrder[i], p) - (i - (n - 1) * 0.5f) * step);
            _ringAngle = fit.sqrMagnitude > 0.0001f ? Mathf.Atan2(fit.y, fit.x) * Mathf.Rad2Deg : _sortRef;
            _ringCount = n;
        }
        else {
            _sortRef = _ringAngle;
            _ringOrder.Sort(_byAngle);
        }

        if (Time.time >= _nextFlip) {
            _orbitDir = -_orbitDir;
            _nextFlip = Time.time + Random.Range(_orbitFlipTime.x, _orbitFlipTime.y);
        }
        _ringAngle += _orbitSpeed * _orbitDir * Time.deltaTime;

        for (int i = 0; i < n; i++) {
            var e = _ringOrder[i];
            float a = _ringAngle + (i - (n - 1) * 0.5f) * step;
            _slotAngle[e] = a;
            _slotPos[e] = p + Dir(a) * _ringJoin[e];
        }
        _ringJoin.Clear();
    }

    static float AngleOf(EnemyBase e, Vector2 p) {
        Vector2 d = (Vector2)e.transform.position - p;
        return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
    }

    static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

    bool CanAttack(EnemyBase e) {
        if (_needClearPath && !e.HasClearPathToPlayer()) return false;
        if (_player != null && Vector2.Distance(e.transform.position, _player.position) > _engageRadius) return false;
        if (_mustBeOnScreen) {
            Camera cam = Camera.main;
            if (cam != null) {
                Vector3 v = cam.WorldToViewportPoint(e.transform.position);
                if (v.x < _screenMargin || v.x > 1 - _screenMargin || v.y < _screenMargin || v.y > 1 - _screenMargin) return false;
            }
        }
        return true;
    }

    void OnDrawGizmosSelected() {
        Transform t = _player;
        if (t == null) { var pc = FindFirstObjectByType<PlayerController>(); if (pc != null) t = pc.transform; }
        if (t == null) return;
        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(t.position, _engageRadius);
        Gizmos.color = new Color(0.3f, 1f, 0.6f, 0.9f);
        foreach (var kv in _slotPos) {
            if (kv.Key == null) continue;
            Gizmos.DrawWireSphere(kv.Value, 0.2f);
            Gizmos.DrawLine(kv.Key.transform.position, kv.Value);
        }
    }
}
