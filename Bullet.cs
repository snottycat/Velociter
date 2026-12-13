using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Bullet : MonoBehaviour
{
    public Weapon _launcher;
    public EnnemiHealth _healthSystem;
    public Rigidbody2D _body;
    public bool _destroyAlways = true;

    void Start()
    {
        GameManager._gameManager._enemiesInScene.Add(gameObject);
        _body.linearVelocity = (_launcher._gun.speed + _launcher._mainUser.GetComponent<Rigidbody2D>().linearVelocity.magnitude * (1f - Vector2.Angle((Vector2)transform.up, (Vector2)_launcher._mainUser.GetComponent<Rigidbody2D>().linearVelocity) / 90f)) * (Vector2)transform.up;
        StartCoroutine(ILifetime(_launcher._gun.lifetime));
    }

    void FixedUpdate()
    {
        transform.rotation = Quaternion.Euler(0, 0, GameManager.DirectionToAngle(_body.linearVelocity));
        if (Vector2.Distance((Vector2)transform.position, Vector2.zero) > GameManager._gameManager._waveManager._border.transform.localScale.x + 5)
        {
            GetComponent<EnnemiHealth>().HealthChange(-GetComponent<EnnemiHealth>()._maxHealth);
        }
    }

    public IEnumerator ILifetime(float duration)
    {
        yield return new WaitForSeconds(duration);
        Destroy(gameObject);
    }
    
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.layer == 6)
        {
            Player._player.HealthChange(-Mathf.RoundToInt(Mathf.Clamp(Mathf.FloorToInt(collision.GetContact(0).relativeVelocity.magnitude * 0.1f) - 1, 0, Mathf.Infinity)));
        }
        if (_destroyAlways)
        {
            GetComponent<EnnemiHealth>().HealthChange(-1);
        }
    }
}
