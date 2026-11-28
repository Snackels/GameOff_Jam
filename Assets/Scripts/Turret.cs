using System.Collections;
using UnityEngine;

public class Turret : MonoBehaviour {
    [SerializeField] Projectile _projectilePrefab;
    [SerializeField] Transform _target;
    [SerializeField] Transform _firePoint;
    [SerializeField] Collider2D _activeZone;
    [Tooltip("Tutorial turret: shuts off for good once the player parries, dodges or Shift-parries one of its shots.")]
    [SerializeField] bool _stopOnSuccess;
    [SerializeField] bool _stopOnParry = true;
    [SerializeField] bool _stopOnDodge = true;
    [SerializeField] bool _stopOnShiftParry = true;
    [SerializeField] float _stopDelay = 0.6f;

    bool _off;

    [Header("Squish")]
    [Tooltip("The turret's sprite. It squashes on every shot and breathes while idle.")]
    [SerializeField] Transform _visual;
    [Tooltip("How flat it squashes on a shot (0.25 = 25%).")]
    [SerializeField] float _shotSquash = 0.25f;
    [Tooltip("Seconds to spring back after a shot.")]
    [SerializeField] float _squashTime = 0.15f;
    [SerializeField] float _breathe = 0.03f;
    [SerializeField] float _breatheSpeed = 3f;

    Vector3 _visualScale;
    float _kick;

    [Header("Pattern")]
    [SerializeField] int _shotsPerGroup = 4;
    [SerializeField] float _shotInterval = 0.15f;
    [SerializeField] float _groupInterval = 1f;
    [SerializeField] float _startDelay = 1f;

    void Start() {
        if (_visual != null) _visualScale = _visual.localScale;
        if (_target == null) {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) _target = pc.transform;
        }
        StartCoroutine(FireLoop());
    }

    void Update() {
        if (_visual == null) return;
        _kick = Mathf.MoveTowards(_kick, 0f, Time.deltaTime / Mathf.Max(0.01f, _squashTime));
        float b = Mathf.Sin(Time.time * _breatheSpeed) * _breathe;
        float q = _shotSquash * _kick;
        _visual.localScale = new Vector3(_visualScale.x * (1f + q - b), _visualScale.y * (1f - q + b), _visualScale.z);
    }

    bool InZone() {
        if (_target == null) return false;
        if (_activeZone == null) return true;
        return _activeZone.OverlapPoint(_target.position);
    }

    IEnumerator FireLoop() {
        while (true) {
            while (!InZone()) {
                if (_off) yield break;
                yield return null;
            }
            yield return new WaitForSeconds(_startDelay);
            while (InZone() && !_off) {
                for (int i = 0; i < _shotsPerGroup && !_off; i++) {
                    Fire();
                    yield return new WaitForSeconds(_shotInterval);
                }
                yield return new WaitForSeconds(_groupInterval);
            }
        }
    }

    void Fire() {
        if (_target == null) return;
        Sfx.Play("TurretShoot");
        Vector3 origin = _firePoint != null ? _firePoint.position : transform.position;
        Vector2 dir = ((Vector2)(_target.position - origin)).normalized;

        _kick = 1f;
        Projectile p = Instantiate(_projectilePrefab, origin, Quaternion.identity);
        p.Init(dir);
        if (_stopOnSuccess) p.Resolved += OnShotResolved;
    }

    void OnShotResolved(HitResult r) {
        if (_off) return;
        bool ok = (r == HitResult.Ignored && _stopOnDodge)
            || ((r == HitResult.Perfect || r == HitResult.Imperfect) && _stopOnParry)
            || (r == HitResult.Freeze && _stopOnShiftParry);
        if (!ok) return;
        StartCoroutine(ShutOff());
    }

    IEnumerator ShutOff() {
        yield return new WaitForSeconds(_stopDelay);
        _off = true;
    }
}
