using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.Rendering.Universal;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public class Player : MonoBehaviour
{
    public static Player _player;
    public GameObject _cam, _UIcam, _backgroundCam;
    public GameObject[] _propels;
    public Rigidbody2D _body;
    public Animator _anim;

    [Header("health")]
    public int _health;
    public int _maxHealth;
    public GameObject _healthCountUI;
    public bool _isDiing = false;

    [Header("Weapon")]
    public Weapon _weapon;
    public bool _isShooting = false;
    public float _range;
    public GameObject _gunWeaponUI;
    public GameObject _laserWeaponUI;
    public GameObject _missileWeaponUI;
    public GameObject _weaponButton;

    [Header("Dash")]
    public int _dashCount;
    public int _maxDash;
    public GameObject _dashCountUI;
    public GameObject _dashButton;
    public bool _canDash = true;

    [Header("Movement")]
    public Vector2 _movement;
    public float _speed;
    public float _acceleration;
    public float _maxSpeed;
    public float _brakeDuration;
    public TMP_Text _speedUI;
    public GameObject _joystick;
    public bool _canMove, _isDrifting = false;
    public GameObject _driftButton;

    [Header("Inventory")]
    public float _money;
    public GameObject _prefabItemUI;
    [SerializeField]public Dictionary<ItemData, int> _storage = new Dictionary<ItemData, int>();

    [Header("UI")]
    public GameObject _prefabGaugeSlotUI;
    public TMP_Text _waveUI;
    public Color _defaultUIColor;
    public float _camCoeff;
    public float _camDamping;


    [Header("Inputs")]
    public Vector2 _worldMousePosition, _savedDirection;
    private InputAction _mousePosition, _direction, _dash, _drift, _shoot, _changeWeapon;

    #region Initiators

    void Awake()
    {
        StopAllCoroutines();
        if (Time.timeScale != 1)
        {
            Time.timeScale = 1f;
        }
        _player = this;
        _mousePosition = InputSystem.actions.FindAction("Mouse Position");
        _direction = InputSystem.actions.FindAction("Direction");
        _dash = InputSystem.actions.FindAction("Dash");
        _drift = InputSystem.actions.FindAction("Drift");
        _shoot = InputSystem.actions.FindAction("Shoot");
        _changeWeapon = InputSystem.actions.FindAction("Change Weapon");
        _weapon._gun.bulletCountUI.text = _weapon._gun.bulletCount.ToString();
        MaxGaugeChange(_healthCountUI, _maxHealth);
        _maxHealth = Mathf.RoundToInt(_maxHealth * 0.5f);
        HealthChange(_maxHealth);
        MaxGaugeChange(_dashCountUI, _maxDash);
        _maxDash = Mathf.RoundToInt(_maxDash * 0.5f);
        DashChange(_maxDash);
        UIChangeColor(_defaultUIColor);
        WeaponChange(1);
    }

    void Start()
    {
        GameManager._gameManager._entitiesInScene.Add(gameObject);
    }

    void OnEnable()
    {
        _mousePosition.performed += InputHub;
        _mousePosition.canceled += InputHub;
        _mousePosition.Enable();
        _direction.performed += InputHub;
        _direction.canceled += InputHub;
        _direction.Enable();
        _dash.performed += InputHub;
        _dash.Enable();
        _drift.performed += InputHub;
        _drift.canceled += InputHub;
        _drift.Enable();
        _shoot.performed += InputHub;
        _shoot.canceled += InputHub;
        _shoot.Enable();
        _changeWeapon.performed += InputHub;
        _changeWeapon.Enable();
    }

    void OnDisable()
    {
        _player = null;
        _mousePosition.performed -= InputHub;
        _mousePosition.canceled -= InputHub;
        _mousePosition.Disable();
        _direction.performed -= InputHub;
        _direction.canceled -= InputHub;
        _direction.Disable();
        _dash.performed -= InputHub;
        _dash.Disable();
        _drift.performed -= InputHub;
        _drift.canceled -= InputHub;
        _drift.Disable();
        _shoot.performed -= InputHub;
        _shoot.canceled -= InputHub;
        _shoot.Disable();
        _changeWeapon.performed -= InputHub;
        _changeWeapon.Disable();
    }

    void FixedUpdate()
    {
        _movement = Vector2.zero;
        if (!_isDiing && _canMove)
        {
            if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Keyboard)
            {
                UpdateDirection();
            }
            if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Mobile && _joystick.transform.gameObject.GetComponent<PinePie.SimpleJoystick.JoystickController>().isDraged)
            {
                UpdateDirection();
            }
        }
        _camCoeff = (GameManager._gameManager._waveManager._border.transform.localScale.x - _cam.GetComponent<Camera>().orthographicSize) / GameManager._gameManager._waveManager._border.transform.localScale.x;
        UpdateCam(_camCoeff, _camDamping);
        UpdateSpeed();
        UpdatePropels();
        if (!_isDrifting)
        {
            _body.linearVelocity = Vector2.ClampMagnitude(_body.linearVelocity, _maxSpeed);
            _movement = Vector2.up * _acceleration;
        }
        if (_isShooting)
        {
            UpdateAim();
        }
        if (_canMove)
        {
            _body.AddRelativeForce(_movement);
        }
    }

    #endregion
    #region Inputs

    public void InputHub(InputAction.CallbackContext context)
    {
        if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Gamepad)
        {
            _joystick.SetActive(false);
            _dashButton.SetActive(false);
            _weaponButton.SetActive(false);
            _driftButton.SetActive(false);
            _laserWeaponUI.transform.parent.localScale = new Vector3(0.05f, 0.05f, 1f);
        }
        else if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Keyboard)
        {
            _joystick.SetActive(false);
            _dashButton.SetActive(false);
            _weaponButton.SetActive(false);
            _driftButton.SetActive(false);
            _laserWeaponUI.transform.parent.localScale = new Vector3(0.05f, 0.05f, 1f);
        }
        else if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Mobile)
        {
            _joystick.SetActive(true);
            _dashButton.SetActive(true);
            _weaponButton.SetActive(true);
            _driftButton.SetActive(true);
            _laserWeaponUI.transform.parent.localScale = new Vector3(0.06f, 0.06f, 1f);
        }
        if (!_isDiing)
        {
            if (context.action == _direction)
            {
                UpdateDirection();
            }
            if (context.action == _dash)
            {
                Dash();
            }
            if (context.action == _drift)
            {
                if (context.performed)
                {
                    _isDrifting = true;
                }
                if (context.canceled)
                {
                    _isDrifting = false;
                }
            }
            if (context.action == _shoot && GameManager._gameManager._currentDevice != GameManager.CurrentDevice.Mobile)
            {
                if (context.performed && !GameManager._gameManager.IsOnUI())
                {
                    _isShooting = true;
                }
                if (context.canceled && _isShooting)
                {
                    _isShooting = false;
                    Shoot();
                }
            }
            if (context.action == _changeWeapon)
            {
                if (int.TryParse(context.control.name, out int value))
                {
                    WeaponChange(value);
                }
                else
                {
                    WeaponChange((int)_weapon._currentWeapon);
                }
            }
        }
    }

    #endregion
    #region Base Movements

    public void UpdateSpeed()
    {
        _speed = _body.linearVelocity.magnitude;
        _speedUI.text = Mathf.Round(_speed) + " m/s";
    }


    public void UpdateDirection()
    {
        if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Gamepad)
        {
            _savedDirection = Vector2.Lerp(_savedDirection, _direction.ReadValue<Vector2>(), 0.5f);
            transform.rotation = Quaternion.Euler(0f, 0f, GameManager.DirectionToAngle(_savedDirection));
        }
        if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Keyboard)
        {
            _worldMousePosition = (Vector2)_cam.GetComponent<Camera>().ScreenToWorldPoint(new Vector3(_mousePosition.ReadValue<Vector2>().x, _mousePosition.ReadValue<Vector2>().y));
            transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, 0f, GameManager.DirectionToAngle(_worldMousePosition - (Vector2)transform.position)), 0.5f);
        }
        if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Mobile)
        {
            _savedDirection = Vector2.Lerp(_savedDirection, (Vector2)(_joystick.transform.GetChild(0).GetChild(0).position - _joystick.transform.GetChild(0).position).normalized, 0.5f);
            transform.rotation = Quaternion.Euler(0f, 0f, GameManager.DirectionToAngle(_savedDirection));
        }
    }

    #endregion
    #region Movement FX

    public void UpdateCam(float coef, float damp)
    {
        _cam.transform.position = Vector3.Lerp(_cam.transform.position, new Vector3(transform.position.x * coef, transform.position.y * coef, _cam.transform.position.z), damp);
        _cam.GetComponent<Camera>().orthographicSize = Mathf.Lerp(_cam.GetComponent<Camera>().orthographicSize, Mathf.Clamp(7.5f + _speed * 0.1f, 5f, 25f), damp);
        _UIcam.transform.position = Vector3.forward * (-60 + _speed * 0.1f);
        _UIcam.GetComponent<Camera>().fieldOfView = Mathf.Clamp(27.5f + _speed * 0.1f, 10f, 30f);
        _backgroundCam.GetComponent<Camera>().fieldOfView = Mathf.Clamp(40 + _speed * 0.5f, 30f, 100f);
    }

    public void UpdatePropels()
    {
        if (!_isDrifting)
        {
            float distance = Vector2.Distance(-_body.linearVelocity, (Vector2)(_propels[0].transform.position - transform.position));
            GameObject closestPropel = null;
            foreach (var item in _propels)
            {
                if (Vector2.Distance(-_body.linearVelocity, (Vector2)(item.transform.position - transform.position)) < distance)
                {
                    distance = Vector2.Distance(-_body.linearVelocity, (Vector2)(item.transform.position - transform.position));
                    closestPropel = item;
                }
                else
                {
                    item.GetComponent<SpriteRenderer>().color = new Color(0f, 1f, 1f, Mathf.Clamp(item.GetComponent<SpriteRenderer>().color.a - 0.05f * Time.fixedDeltaTime, 0.3f, 0.6f));
                    item.GetComponent<Light2D>().intensity = Mathf.Clamp(item.GetComponent<Light2D>().intensity - (_maxSpeed * 0.1f * Time.fixedDeltaTime), 0.5f, _maxSpeed * 0.1f);
                }
            }
            if (closestPropel != null)
            {
                closestPropel.GetComponent<SpriteRenderer>().color = new Color(0f, 1f, 1f, Mathf.Clamp(closestPropel.GetComponent<SpriteRenderer>().color.a + 0.5f * Time.fixedDeltaTime, 0.3f, 0.6f));
                closestPropel.GetComponent<Light2D>().intensity = Mathf.Clamp(closestPropel.GetComponent<Light2D>().intensity + (_maxSpeed * 0.1f * Time.fixedDeltaTime), 0.5f, _maxSpeed * 0.1f);
            }
        }
        else
        {
            foreach (var item in _propels)
            {
                item.GetComponent<SpriteRenderer>().color = new Color(0f, 1f, 1f, Mathf.Clamp(item.GetComponent<SpriteRenderer>().color.a - 0.5f * Time.fixedDeltaTime, 0f, 1f));
                item.GetComponent<Light2D>().intensity = Mathf.Clamp(item.GetComponent<Light2D>().intensity - (_maxSpeed * 0.2f * Time.fixedDeltaTime), 0f, _maxSpeed * 0.1f);
            }
        }
    }

    #endregion
    #region State change

    public void ChangeShootState(bool state)
    {
        _isShooting = state;
    }

    public void ChangeDriftState(bool state)
    {
        _isDrifting = state;
        print(state);
    }

    public void CanMove(bool input)
    {
        _canMove = input;
        if (input)
        {
            _body.linearDamping = 0f;
            
        }
        else
        {
            _body.linearDamping = 3f;
        }
    }

    #endregion
    #region Weapon

    public void UpdateAim()
    {
        if (_weapon._currentWeaponState == Weapon.CurrentState.Waiting)
        {
            if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Gamepad || GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Mobile)
            {
                switch (_weapon._currentWeapon)
                {
                    case Weapon.CurrentWeapon.Gun:
                        _weapon._gun.Shoot(Color.orange);
                        if (_weapon._gun.bulletCount <= 0)
                        {
                            _gunWeaponUI.GetComponentInChildren<Animator>().Play("cooldownUI");
                            _gunWeaponUI.GetComponentInChildren<Animator>().SetFloat("speed", 1 / _weapon._gun.reloadDuration);
                        }
                        break;
                    case Weapon.CurrentWeapon.Laser:
                        _weapon._laser.AimCheck(Color.red);
                        break;
                    case Weapon.CurrentWeapon.Rocket:
                        _weapon._rocket.AimCheck(GameManager.DirectionToAngle(_savedDirection), Color.red);
                        break;
                }
            }
            if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Keyboard)
            {
                switch (_weapon._currentWeapon)
                {
                    case Weapon.CurrentWeapon.Gun:
                        _weapon._gun.Shoot(Color.orange);
                        if (_weapon._gun.bulletCount <= 0)
                        {
                            _gunWeaponUI.GetComponentInChildren<Animator>().Play("cooldownUI");
                            _gunWeaponUI.GetComponentInChildren<Animator>().SetFloat("speed", 1 / _weapon._gun.reloadDuration);
                        }
                        break;
                    case Weapon.CurrentWeapon.Laser:
                        _weapon._laser.AimCheck(Color.red);
                        break;
                    case Weapon.CurrentWeapon.Rocket:
                        _weapon._rocket.AimCheck(_worldMousePosition, Color.red);
                        break;
                }
            }
        }
    }

    public void Shoot()
    {
        _isShooting = false;
        if (_weapon._currentWeaponState == Weapon.CurrentState.Waiting)
        {
            if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Gamepad || GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Mobile)
            {
                switch (_weapon._currentWeapon)
                {
                    case Weapon.CurrentWeapon.Laser:
                        _weapon._laser.Shoot(Color.white);
                        _laserWeaponUI.GetComponentInChildren<Animator>().Play("cooldownUI");
                        _laserWeaponUI.GetComponentInChildren<Animator>().SetFloat("speed", 1 / _weapon._laser.cooldownDuration);
                        break;
                    case Weapon.CurrentWeapon.Rocket:
                        _weapon._rocket.Shoot(GameManager.DirectionToAngle(_savedDirection), Color.red);
                        _missileWeaponUI.GetComponentInChildren<Animator>().Play("cooldownUI");
                        _missileWeaponUI.GetComponentInChildren<Animator>().SetFloat("speed", 1 / _weapon._rocket.cooldownDuration);
                        break;
                }
            }
            if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Keyboard)
            {
                switch (_weapon._currentWeapon)
                {
                    case Weapon.CurrentWeapon.Laser:
                        _weapon._laser.Shoot(Color.white);
                        _laserWeaponUI.GetComponentInChildren<Animator>().Play("cooldownUI");
                        _laserWeaponUI.GetComponentInChildren<Animator>().SetFloat("speed", 1 / _weapon._laser.cooldownDuration);
                        break;
                    case Weapon.CurrentWeapon.Rocket:
                        _weapon._rocket.Shoot(_worldMousePosition, Color.red);
                        _missileWeaponUI.GetComponentInChildren<Animator>().Play("cooldownUI");
                        _missileWeaponUI.GetComponentInChildren<Animator>().SetFloat("speed", 1 / _weapon._rocket.cooldownDuration);
                        break;
                }
            }
        }
    }

    public void WeaponChange(int value)
    {
        _weapon._line.enabled = false;
        _weapon._viseur.SetActive(false);
        if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Gamepad && _changeWeapon.WasPerformedThisFrame())
        {
            _weapon._currentWeapon = (Weapon.CurrentWeapon)Mathf.Clamp((int)_weapon._currentWeapon + Mathf.Round(_changeWeapon.ReadValue<float>()), 1, 3);
        }
        else if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Keyboard || GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Mobile || !_changeWeapon.WasPerformedThisFrame())
        {
            _weapon._currentWeapon = (Weapon.CurrentWeapon)Mathf.Clamp(value, 1, 3);
        }
        switch (_weapon._currentWeapon)
        {
            case Weapon.CurrentWeapon.Gun:
                _gunWeaponUI.GetComponent<Image>().color = new Color(1f, 0, 0, 1f);
                _laserWeaponUI.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.1f);
                _missileWeaponUI.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.1f);
                break;
            case Weapon.CurrentWeapon.Laser:
                _gunWeaponUI.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.1f);
                _laserWeaponUI.GetComponent<Image>().color = new Color(1f, 0, 0, 1f);
                _missileWeaponUI.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.1f);
                break;
            case Weapon.CurrentWeapon.Rocket:
                _gunWeaponUI.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.1f);
                _laserWeaponUI.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.1f);
                _missileWeaponUI.GetComponent<Image>().color = new Color(1f, 0f, 0f, 1f);
                break;
        }
    }

    #endregion
    #region Dash

    public void Dash(Vector2 input = default)
    {
        if (_canDash)
        {
            DashChange(-1);
            if (input != default)
            {
                _body.linearVelocity = input * _speed;
            }
            else
            {
                if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Keyboard || GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Mobile)
                {
                    _body.linearVelocity = (_worldMousePosition - (Vector2)transform.position).normalized * _speed;
                }
                else if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Gamepad)
                {
                    _body.linearVelocity = _direction.ReadValue<Vector2>() * _speed;
                }
            }
            GameObject particle = Instantiate(GameManager._gameManager._dashParticle);
            particle.transform.position = transform.position;
            var main = particle.GetComponent<ParticleSystem>().main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startSpeed.constantMin * _speed / 2, GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startSpeed.constantMax * _speed);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMin.r, GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMin.g, GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMin.b, Mathf.Clamp(_speed / _maxSpeed - 0.1f, 0, 1)), new Color(GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMax.r, GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMax.g, GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMax.b, Mathf.Clamp(_speed / _maxSpeed + 0.1f, 0, 1)));
            var emission = particle.GetComponent<ParticleSystem>().emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().emission.rateOverTime.constant * _speed / _maxSpeed);
        }
    }

    public void Dash()
    {
        if (_canDash)
        {
            DashChange(-1);
            if ( GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Mobile)
            {
                _body.linearVelocity = _savedDirection * _speed;
            }
            if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Keyboard)
            {
                _body.linearVelocity = (_worldMousePosition - (Vector2)transform.position).normalized * _speed;
            }
            else if (GameManager._gameManager._currentDevice == GameManager.CurrentDevice.Gamepad)
            {
                _body.linearVelocity = _direction.ReadValue<Vector2>() * _speed;
            }
            GameObject particle = Instantiate(GameManager._gameManager._dashParticle);
            particle.transform.position = transform.position;
            var main = particle.GetComponent<ParticleSystem>().main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startSpeed.constantMin * _speed / 2, GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startSpeed.constantMax * _speed);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMin.r, GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMin.g, GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMin.b, Mathf.Clamp(_speed / _maxSpeed - 0.1f, 0, 1)), new Color(GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMax.r, GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMax.g, GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().main.startColor.colorMax.b, Mathf.Clamp(_speed / _maxSpeed + 0.1f, 0, 1)));
            var emission = particle.GetComponent<ParticleSystem>().emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(GameManager._gameManager._dashParticle.GetComponent<ParticleSystem>().emission.rateOverTime.constant * _speed / _maxSpeed);
        }
    }

    #endregion
    #region Gauges

    public void HealthChange(int amout)
    {
        _health = Mathf.Clamp(_health + amout, 0, _maxHealth);
        if (Mathf.Sign(amout) == 1)
        {
            GaugeChangeUI(_healthCountUI, amout, Color.green);
        }
        else
        {
            GaugeChangeUI(_healthCountUI, amout, Color.green);
            if (!_isDiing)
            {
                UIChangeColor(Color.red, 0.1f);
            }
            _anim.Play("damageTaken");
            GameManager._gameManager.Shake(_healthCountUI, 5, amout * 0.2f);
        }
        if (_health <= 0)
        {
            StartCoroutine(IDie());
        }
    }

    public void DashChange(int amout)
    {
        _dashCount = Mathf.Clamp(_dashCount + amout, 0, _maxDash);
        GaugeChangeUI(_dashCountUI, amout, Color.cyan);
        if (_dashCount == 0 && _canDash)
        {
            _canDash = false;
        }
        else if (_dashCount != 0 && !_canDash)
        {
            _canDash = true;
        }
    }

    public void MaxGaugeChange(GameObject gauge, int amout)
    {
        if (gauge == _healthCountUI)
        {
            _maxHealth = Mathf.Max(amout + _maxHealth, 1);
        }
        else if (gauge == _dashCountUI)
        {
            _maxDash = Mathf.Max(amout + _maxDash, 1);
        }
        if (Math.Sign(amout) == 1)
        {
            for (int i = 0; i < amout; i++)
            {
                GameObject health = Instantiate(_prefabGaugeSlotUI, gauge.transform);
                health.GetComponent<Image>().color = Color.clear;
            }
        }
        else
        {
            for (int i = 0; i < amout; i++)
            {
                if (gauge.transform.childCount > 0)
                {
                    Destroy(gauge.transform.GetChild(gauge.transform.childCount - 1));
                }
                else
                {
                    break;
                }
            }
        }
    }

    public void GaugeChangeUI(GameObject list, int amout, Color color)
    {
        int i = Mathf.Abs(amout);
        int goalValue = Mathf.Clamp(amout, 0, 1);
        if (amout !=  0)
        {
            for (int a = (list.transform.childCount - 1) * Mathf.Abs(goalValue - 1); a != (list.transform.childCount + 1) * goalValue - 1; a += Mathf.RoundToInt(Mathf.Sign(amout)))
            {
                if (i > 0)
                {
                    if (list.transform.GetChild(a).GetComponent<Image>().color.a == Mathf.Abs(goalValue - 1))
                    {
                        color.a = goalValue;
                        list.transform.GetChild(a).GetComponent<Image>().color = color;
                        i--;
                    }
                }
                else
                {
                    break;
                }
            }
        }
    }

    #endregion
    #region Inventory

    public void ItemChange(ItemData data, int amout = 1)
    {
        if (_storage.ContainsKey(data))
        {
            _storage[data] += amout;
            if (_storage[data] <= 0)
            {
                _storage.Remove(data);
            }
        }
        else if (amout >= 1)
        {
            _storage.Add(data, amout);
        }
    }

    #endregion
    #region Random Functions

    public IEnumerator IDie(float slowMotionDuration = 2f)
    {
        _isDiing = true;
        UIChangeColor(Color.red);
        foreach (var item in _propels)
        {
            item.GetComponent<SpriteRenderer>().color = new Color(0f, 1f, 1f, 0f);
        }
        _isDrifting = true;
        _body.linearDamping = 1f;
        Time.timeScale = 0.2f;
        yield return new WaitForSecondsRealtime(slowMotionDuration);
        Time.timeScale = 1f;
        GameManager._gameManager.SceneChange("Menu");
    }

    public void UIChangeColor(Color color, float during = 0, GameObject UI = null)
    {
        if (UI == null)
        {
            if (during == 0)
            {
                _healthCountUI.GetComponent<Image>().color = color;
                _dashCountUI.GetComponent<Image>().color = color;
                _speedUI.gameObject.transform.parent.gameObject.GetComponent<Image>().color = color;
                _waveUI.gameObject.transform.parent.gameObject.GetComponent<Image>().color = color;
                _laserWeaponUI.transform.parent.gameObject.GetComponent<Image>().color = color;
            }
            else
            {
                StartCoroutine(IChangeColor(color, _healthCountUI.GetComponent<Image>(), during));
                StartCoroutine(IChangeColor(color, _dashCountUI.GetComponent<Image>(), during));
                StartCoroutine(IChangeColor(color, _speedUI.gameObject.transform.parent.gameObject.GetComponent<Image>(), during));
                StartCoroutine(IChangeColor(color, _waveUI.gameObject.transform.parent.gameObject.GetComponent<Image>(), during));
                StartCoroutine(IChangeColor(color, _laserWeaponUI.transform.parent.gameObject.GetComponent<Image>(), during));
            }
        }
        else
        {
            if (during == 0)
            {
                UI.GetComponent<Image>().color = color;
            }
            else
            {
                IChangeColor(color, UI.GetComponent<Image>(), during);
            }
        }

        IEnumerator IChangeColor(Color timedColor, Image target, float duration)
        {
            target.color = timedColor;
            yield return new WaitForSeconds(duration);
            target.color = _defaultUIColor;
        }
    }

    #endregion
}