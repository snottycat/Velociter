using UnityEngine;
using System.Collections;

public class Item : MonoBehaviour
{
    public ItemData _data;
    public SpriteRenderer _renderer;
    public TrailRenderer _trail;
    public CircleCollider2D _collider;
    public CircleCollider2D _triggerCollider;

    void Start()
    {
        GameManager._gameManager._entitiesInScene.Add(gameObject);
        if (_data.sprite.Length <= 1)
        {
            _renderer.sprite = _data.sprite[0];
        }
        else
        {
            int a = Random.Range(0, _data.sprite.Length);
            _renderer.sprite = _data.sprite[a];
        }
        _collider.radius = _data.size * 0.5f;
        _triggerCollider.radius = _collider.radius + 0.5f;
        _trail.startWidth = _data.size;
        _trail.startColor = _data.mainColor;
        _trail.endColor = Color.clear;
        StartCoroutine(IDespawn(_data.despawnTime));
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.layer == 6)
        {
            Player._player.ItemChange(_data);
            GameManager._gameManager._entitiesInScene.Remove(gameObject);
            Destroy(gameObject);
        }
    }

    public IEnumerator IDespawn(float duration)
    {
        yield return new WaitForSeconds(duration);
        Destroy(gameObject);
    }
}
