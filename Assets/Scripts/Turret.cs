using System.Collections;
using UnityEngine;

public class Turret : MonoBehaviour {
    [SerializeField] Projectile _projectilePrefab;
    [SerializeField] Transform _target;
    [SerializeField] Transform _firePoint;

    [Header("Pattern")]
    [SerializeField] int _shotsPerGroup = 4;
    [SerializeField] float _shotInterval = 0.15f;
    [SerializeField] float _groupInterval = 1f;
    [SerializeField] float _startDelay = 1f;

    void Start() {
        StartCoroutine(FireLoop());
    }

    IEnumerator FireLoop() {
        yield return new WaitForSeconds(_startDelay);
        while (true) {
            for (int i = 0; i < _shotsPerGroup; i++) {
                Fire();
                yield return new WaitForSeconds(_shotInterval);
            }
            yield return new WaitForSeconds(_groupInterval);
        }
    }

    void Fire() {
        if (_target == null) return;
        Vector3 origin = _firePoint != null ? _firePoint.position : transform.position;
        Vector2 dir = ((Vector2)(_target.position - origin)).normalized;

        Projectile p = Instantiate(_projectilePrefab, origin, Quaternion.identity);
        p.Init(dir);
    }
}
