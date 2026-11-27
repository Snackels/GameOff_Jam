using UnityEngine;

// Placeholder SQUARE: walks up to you and does a COMBO of strikes with set gaps,
// so you have to chain-parry in rhythm. Each strike has a small white "tell" flash right before it.
// Shift-parry a strike to freeze it and get free hits.
public class EnemyMelee : EnemyBase {
    [SerializeField] float _moveSpeed = 1.6f;
    [SerializeField] float _aggroRange = 8f;
    [SerializeField] float _attackRange = 1.1f;          // starts the combo when this close

    [Header("Combo")]
    [SerializeField] float _windup = 0.5f;               // big warning before the combo
    [SerializeField] Color _windupColor = new Color(1f, 0.5f, 0.2f);
    [Tooltip("Gap before each strike. Length = number of strikes. First is after the wind-up.")]
    [SerializeField] float[] _strikeGaps = { 0.15f, 0.4f, 0.4f, 0.7f };
    [SerializeField] float _tellTime = 0.12f;            // white flash before each strike
    [SerializeField] float _strikeReach = 1.3f;
    [SerializeField] float _strikeArc = 70f;             // degrees either side of where it swings
    [SerializeField] float _strikeLunge = 2f;            // little step forward per strike
    [SerializeField] float _damage = 12f;
    [SerializeField] float _recovery = 0.9f;             // open for punishment after the combo
    [Header("Stay on the player between strikes")]
    [Tooltip("Before each strike it steps back in to this distance, so every strike reaches you (parry knockback can't make it whiff).")]
    [SerializeField] float _comboDistance = 0.8f;
    [Tooltip("How fast it closes the gap between strikes.")]
    [SerializeField] float _comboStepSpeed = 5f;

    [Header("Strike visual")]
    [SerializeField] SpriteRenderer _strikeFx;           // child bar that flashes toward the swing
    [SerializeField] float _strikeFxTime = 0.1f;

    enum State { Chase, Windup, Combo, Recover }
    State _state = State.Chase;
    float _timer;
    int _strike;
    bool _told;
    Vector2 _swingDir = Vector2.right;
    float _fxTimer;

    protected override void Tick() {
        _timer -= Time.deltaTime;
        UpdateFx();
        Vector2 to = ToPlayer;

        switch (_state) {
            case State.Chase:
                if (to.magnitude > _aggroRange) { Move(Vector2.zero); break; }
                if (to.magnitude > _attackRange) { Move(to.normalized * _moveSpeed); break; }
                Move(Vector2.zero);
                _state = State.Windup; _timer = _windup;
                if (Flash != null) Flash.Blink(_windupColor, 3, _windup / 3f, 0.8f);
                break;

            case State.Windup:
                Move(Vector2.zero);
                if (_timer <= 0) { _state = State.Combo; _strike = 0; StartGap(); }
                break;

            case State.Combo:
                // between strikes: walk back in on purpose, stop moving once the tell starts
                if (!_told && to.magnitude > _comboDistance) Move(to.normalized * Mathf.Min(_comboStepSpeed, (to.magnitude - _comboDistance) / Mathf.Max(0.01f, Time.deltaTime)));
                else if (!_told) Move(Vector2.zero);
                if (!_told && _timer <= _tellTime) {
                    Move(Vector2.zero);
                    _told = true;
                    _swingDir = to.sqrMagnitude > 0.0001f ? to.normalized : _swingDir;   // aim locks at the tell
                    if (Flash != null) Flash.Pulse(0.9f, _tellTime);
                }
                if (_timer <= 0) {
                    Strike();
                    _strike++;
                    if (_strike >= _strikeGaps.Length) { _state = State.Recover; _timer = _recovery; }
                    else StartGap();
                }
                break;

            case State.Recover:
                Move(Vector2.zero);
                if (_timer <= 0) _state = State.Chase;
                break;
        }
    }

    void StartGap() {
        _timer = Mathf.Max(_strikeGaps[_strike], _tellTime + 0.01f);
        _told = false;
    }

    void Strike() {
        Move(_swingDir * _strikeLunge);
        ShowFx();
        Vector2 to = ToPlayer;
        if (to.magnitude <= _strikeReach && Vector2.Angle(_swingDir, to) <= _strikeArc) {
            StrikePlayer(Pos, _damage);
        }
    }

    void ShowFx() {
        if (_strikeFx == null) return;
        _fxTimer = _strikeFxTime;
        _strikeFx.enabled = true;
        _strikeFx.transform.position = Pos + _swingDir * (_strikeReach * 0.5f);
        _strikeFx.transform.right = _swingDir;
        _strikeFx.transform.localScale = new Vector3(_strikeReach, 0.12f, 1f);
    }

    void UpdateFx() {
        if (_strikeFx == null) return;
        _fxTimer -= Time.deltaTime;
        _strikeFx.enabled = _fxTimer > 0;
        Color c = _strikeFx.color; c.a = Mathf.Clamp01(_fxTimer / _strikeFxTime); _strikeFx.color = c;
    }

    protected override void OnInterrupted() {
        _state = State.Recover;
        _timer = _recovery;
        Move(Vector2.zero);
        if (_strikeFx != null) _strikeFx.enabled = false;
    }
}
