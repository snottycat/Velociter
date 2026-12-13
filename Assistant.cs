using System;
using System.Collections;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class Assistant : MonoBehaviour
{
    public Rigidbody2D _body;
    public GameObject _motor, _interactionScreen, _inventoryDisplay, _marketDisplay;
    public float _travelSpining, _spining, spiningTime;
    public List<GameManager.Exchange> _market = new List<GameManager.Exchange>();
    public bool inInteract;

    void Start()
    {
        _spining = _travelSpining;
        _interactionScreen.transform.SetParent(null);
        _interactionScreen.GetComponent<Canvas>().worldCamera = Player._player._UIcam.GetComponent<Camera>();
    }

    void FixedUpdate()
    {
        if (_spining > 0.01)
        {
            _motor.transform.Rotate(0, 0, _spining);
            _spining -= (Time.fixedDeltaTime * _travelSpining) / spiningTime;
            _motor.GetComponent<Light2D>().intensity = Mathf.Clamp(_spining / _travelSpining * 5f, 2f, 5f);
            _motor.GetComponent<Light2D>().pointLightOuterRadius = Mathf.Clamp(_spining / _travelSpining * 4f, 1f, 5f);

        }
        else
        {
            _spining = 0;
        }
        if (!inInteract && Vector2.Distance(transform.position, Player._player.transform.position) <= 5f)
        {
            inInteract = true;
            Player._player.CanMove(false);
            _interactionScreen.SetActive(true);
        }
    }

    public void RepairPlayer()
    {
        Player._player.HealthChange(1);
    }

    public void AddMaxHealth()
    {
        Player._player.MaxGaugeChange(Player._player._healthCountUI, 1);
    }

    public void ProceedToExchange(int index)
    {
        _market[index].Proceed();
    }

    public void UpdateInventoryDisplay()
    {
        for (int i = 0; i < _inventoryDisplay.transform.childCount; i++)
        {
            Destroy(_inventoryDisplay.transform.GetChild(i).gameObject);
        }
        foreach (var item in Player._player._storage)
        {
            GameManager._gameManager.DisplayItem(item, _inventoryDisplay);
        }
    }

    public void UpdateMarketDisplay()
    {
        for (int i = 0; i < _marketDisplay.transform.childCount; i++)
        {
            Destroy(_marketDisplay.transform.GetChild(i).gameObject);
        }
        foreach (var item in _market)
        {
            item.Display(_marketDisplay);
        }
    }
}
