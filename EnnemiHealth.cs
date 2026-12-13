using UnityEngine;
using Random = UnityEngine.Random;
using TMPro;
using System;
using UnityEngine.Events;
using System.Collections.Generic;

public class EnnemiHealth : MonoBehaviour
{
    public int _health, _maxHealth;
    public bool _canHealthChange = true, _displayDamage = false;
    public float _impactDamageCoeff = 1f;
    public List<GameManager.Loot> _lootTable = new List<GameManager.Loot>();
    public List<Collider2D> _colliderList = new List<Collider2D>();
    public Animator _animator;
    public UnityEvent _onDieEvent = new UnityEvent();

    public void Awake()
    {
        _health = _maxHealth;
    }

    public void HealthChange(int value)
    {
        if (_canHealthChange)
        {
            _health += value;
            if (Mathf.Sign(value) == -1 && _animator != null)
            {
                _animator.Play("damageTaken");
            }
            if (_health <= 0)
            {
                GameManager._gameManager._entitiesInScene.Remove(gameObject);
                GameManager._gameManager._enemiesInScene.Remove(gameObject);
                if (TryGetComponent<Enemy>(out Enemy enemy))
                {
                    Player._player.DashChange(enemy._difficulty);
                    if (enemy._pin != null)
                    {
                        Destroy(enemy._pin);
                    }
                }
                if (TryGetComponent<Missile>(out Missile missile))
                {
                    missile.Explode();
                }
                _onDieEvent.Invoke();
                foreach (var item in _lootTable)
                {
                    if (item.IsDropping())
                    {
                        item.Drop(gameObject.transform.position, new Vector2(Random.Range(-4f, 4f), Random.Range(-4f, 4f)));
                    }
                }
                Destroy(gameObject);
            }
        }
    }

    public void Bleed(float power)
    {
        float size = transform.localScale.magnitude;
        GameManager.BleedParticleEffect((Vector2)transform.position, power * size, size * 0.5f);
    }

    public void OnCollisionEnter2D(Collision2D collision)
    {
        if (_colliderList.Count == 0 || _colliderList.Contains(collision.otherCollider))
        {
            float impactPower = collision.GetContact(0).relativeVelocity.magnitude;
            int damage = Mathf.RoundToInt(Mathf.Clamp(Mathf.FloorToInt(impactPower * 0.1f * _impactDamageCoeff) - 1, 0, Mathf.Infinity));
            HealthChange(-damage);
            GameManager.HitParticleEffect(collision.GetContact(0).point, impactPower);
        }
    }
}
