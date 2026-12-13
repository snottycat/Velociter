using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using Random = UnityEngine.Random;
using UnityEngine.InputSystem.LowLevel;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public class GameManager : MonoBehaviour
{
    [Header("General")]
    public static GameManager _gameManager;
    public enum GameState {InMenu = 0, InWaveGame = 1, InPause = 2}
    public enum CurrentDevice {Gamepad, Keyboard, Mobile, Unknow}
    public GameState _gameState;
    public CurrentDevice _currentDevice;
    public bool _sceneLoaded;
    public Texture2D _cursorSprite;

    [Header("Menu")]
    public GameObject _firstSelected;
    public TMP_Text _versionDisplay;

    [Header("WaveMode")]
    public WaveManager _waveManager;
    public bool inWave = true;
    public bool inIntermission = false;
    public List<GameObject> _enemiesInScene = new List<GameObject>();
    public List<GameObject> _entitiesInScene = new List<GameObject>();

    [Header("Prefabs")]
    public ItemData[] _items;
    public GameObject _itemPrefab;
    public GameObject _exchangeDisplayPrefab;
    public GameObject _damageDisplayPrefab;
    public GameObject _asteroidPrefab;
    public GameObject _borderPrefab;
    public GameObject _assistantPrefab;
    public List<GameObject> _enemiesPrefabs = new List<GameObject>();

    [Header("Particles")]
    public GameObject _explosionParticle;
    public GameObject _hitParticle;
    public GameObject _dashParticle;
    public GameObject _spawnParticle;
    public GameObject _bloodParticle;

#region Wave Manager

    [Serializable]
    public class WaveManager
    {
        public GameManager script;
        public int _waveNumber;
        public float _waveChangeDuration, _intermissionDuration, _enemyNumberCoef;
        public GameObject _border, _asteroidGroup;
        public List<GameObject> _enemiesToSpawn = new List<GameObject>();

        public IEnumerator IWaveChange()
        {
            script.inWave = false;
            _waveNumber++;
            _enemiesToSpawn.Clear();
            if ((_waveNumber - 1) % 5 == 0 && _waveNumber - 1 != 0)
            {
                yield return new WaitForSeconds(_waveChangeDuration);
                script.inIntermission = true;
                Player._player._waveUI.text = "Intermission";
                Player._player._weapon.CanWork(false);
                script.StartCoroutine(ISpawnEntity(script._assistantPrefab, 3f, 5f));
                yield return new WaitForSeconds(_intermissionDuration);
                Player._player._weapon.CanWork(true);
                Player._player.CanMove(true);
                script.inIntermission = false;
            }
            for (int restDifficulty = _waveNumber; restDifficulty > 0;)
            {
                GameObject enemyToAdd = script._enemiesPrefabs[0];
                foreach(var item in script._enemiesPrefabs)
                {
                    if (item.GetComponent<Enemy>()._difficulty <= Mathf.CeilToInt(restDifficulty * _enemyNumberCoef) && item.GetComponent<Enemy>()._difficulty > enemyToAdd.GetComponent<Enemy>()._difficulty)
                    {
                        enemyToAdd = item;
                    }
                }
                restDifficulty -= enemyToAdd.GetComponent<Enemy>()._difficulty;
                _enemiesToSpawn.Add(enemyToAdd);
            }
            yield return new WaitForSeconds(_waveChangeDuration);
            Player._player.HealthChange(1);
            Player._player._waveUI.text = "Wave " + _waveNumber;
            foreach(var item in _enemiesToSpawn)
            {
                script.StartCoroutine(ISpawnEntity(item));
            }
            script.inWave = true;
        }

        public IEnumerator ISpawnEntity(GameObject entity, float duration = 2f, float distanceMin = 5f, float distanceMax = Mathf.Infinity)
        {
            GameObject entityInstance = Instantiate(entity);
            script._entitiesInScene.Add(entityInstance);
            entityInstance.SetActive(false);
            entityInstance.transform.position = SeachEntitySpawn(entity, distanceMin, distanceMax);
            float power = (entityInstance.transform.localScale.x + entityInstance.transform.localScale.y) * 0.5f;
            GameObject particle = Instantiate(script._spawnParticle);
            particle.transform.position = entityInstance.transform.position;

            var main = particle.GetComponent<ParticleSystem>().main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(duration);

            var emission = particle.GetComponent<ParticleSystem>().emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(emission.rateOverTime.constant * Mathf.Clamp(power * 0.25f, 1f, 2f));
            
            var shape = particle.GetComponent<ParticleSystem>().shape;
            shape.radius = Mathf.Clamp(power + 3f, 2f, 15f);
            particle.GetComponentInChildren<ParticleSystemForceField>().endRange = shape.radius;
            yield return new WaitForSeconds(duration);
            entityInstance.SetActive(true);
            Destroy(particle.GetComponent<PointEffector2D>());
            Destroy(particle.GetComponent<Collider2D>());
            particle.GetComponentInChildren<ParticleSystemForceField>().gravity = -3f;
            particle.GetComponentInChildren<ParticleSystemForceField>().gravityFocus = 0f;
            particle.GetComponentInChildren<ParticleSystemForceField>().endRange = 0.5f;
            particle.GetComponentInChildren<ParticleSystemForceField>().drag = 0f;
        }

        public Vector2 SeachEntitySpawn(GameObject entity, float distanceMin = 5f, float distanceMax = Mathf.Infinity)
        {
            bool canSpawn = true;
            for (int security = 0; security < 100; security++)
            {
                for (int i = 1; i < Mathf.RoundToInt(this._border.transform.localScale.x / 2 - Mathf.Max(entity.transform.localScale.x, entity.transform.localScale.y) - 2.5f); i++)
                {
                    canSpawn = true;
                    Vector2 spawnPos = Random.insideUnitCircle * i;
                    if (Vector2.Distance(spawnPos, Player._player.gameObject.transform.position) < distanceMin || Vector2.Distance(spawnPos, Player._player.gameObject.transform.position) > distanceMax)
                    {
                        canSpawn = false;
                    }
                    if (script._entitiesInScene.Count > 0)
                    {
                        foreach (var item in script._entitiesInScene)
                        {
                            if (item != null)
                            {
                                if (Vector2.Distance(spawnPos, item.transform.position) < distanceMin)
                                {
                                    canSpawn = false;
                                    break;
                                }
                            }
                        }
                    }
                    if (canSpawn)
                    {
                        return spawnPos;
                    }
                }
                if (!canSpawn)
                {
                    this._border.transform.localScale += Vector3.one * 5f;
                }
            }
            return Vector2.zero;
        }

        public WaveManager(GameManager script, WaveManager ancienWave)
        {
            this.script = script;
            this._waveNumber = ancienWave._waveNumber;
            this._waveChangeDuration = ancienWave._waveChangeDuration;
            this._intermissionDuration = ancienWave._intermissionDuration;
            this._enemyNumberCoef = ancienWave._enemyNumberCoef;
        }
    }

#endregion
#region Items and trades

    [Serializable]
    public class Loot
    {
        public ItemData data;
        [Range(0f, 1f)]
        public float dropProba;

        public bool IsDropping()
        {
            if (Random.value <= dropProba)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public GameObject Drop(Vector2 pos, Vector2 velocity)
        {
            GameObject item = Instantiate(GameManager._gameManager._itemPrefab);
            item.transform.position = pos;
            item.transform.localScale = Vector3.one * data.size;
            item.GetComponent<Rigidbody2D>().linearVelocity = velocity;
            item.GetComponent<Item>()._data = data;
            return item;
        }
    }

    [Serializable]
    public class Exchange
    {
        public string name;
        public GameObject exchangeUI;
        public float moneyCost;
        [Header("terms")]
        public UnityEvent reward;
        [SerializeField] public Dictionary<ItemData, int> cost = new Dictionary<ItemData, int>();


        public bool CanProceed()
        {
            foreach (var item in cost)
            {
                if (!Player._player._storage.ContainsKey(item.Key))
                {
                    return false;
                }
                else
                {
                    if (Player._player._storage[item.Key] < item.Value)
                    {
                        return false;
                    }
                }
            }
            if (Player._player._money < moneyCost)
            {
                return false;
            }
            return true;
        }

        public void Display(GameObject panel)
        {
            GameObject exchange = Instantiate(GameManager._gameManager._exchangeDisplayPrefab, panel.transform);
            GameObject costPanel = null;
            Button button = null;
            if (exchange.transform.GetChild(0).TryGetComponent<Button>(out button))
            {
                costPanel = exchange.transform.GetChild(1).gameObject;
            }
            else
            {
                costPanel = exchange.transform.GetChild(0).gameObject;
            }
            button.transform.GetChild(0).GetComponent<TMP_Text>().text = name;
            button.onClick.AddListener(Proceed);
            foreach (var item in cost)
            {
                GameObject current = GameManager._gameManager.DisplayItem(item, costPanel);
                current.transform.GetChild(1).GetComponent<TMP_Text>().text = item.Value.ToString();
                bool enough = false;
                if (Player._player._storage.ContainsKey(item.Key))
                {
                    if (Player._player._storage[item.Key] >= item.Value)
                    {
                        enough = true;
                    }
                }
                if (!enough)
                {
                    current.GetComponent<Image>().color = Color.red;
                    current.transform.GetChild(1).GetComponent<TMP_Text>().color = Color.red;
                }
            }
            exchangeUI = exchange;
        }

        public void Proceed()
        {
            if (CanProceed())
            {
                foreach (var item in cost)
                {
                    Player._player.ItemChange(item.Key, -item.Value);
                }
                Player._player._money -= moneyCost;
                reward.Invoke();
            }
        }
    }

    public GameObject DisplayItem(KeyValuePair<ItemData, int> datas, GameObject panel)
    {
        GameObject displayedItem = Instantiate(Player._player._prefabItemUI, panel.transform);
        displayedItem.transform.GetChild(0).GetComponent<Image>().sprite = datas.Key.sprite[0];
        displayedItem.transform.GetChild(1).GetComponent<TMP_Text>().text = datas.Value.ToString();
        return displayedItem;
    }

#endregion
#region Auto called

    public void Awake()
    {
        if (_gameManager == null)
        {
            _gameManager = this;
            _gameState = GameState.InMenu;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(_gameManager.gameObject);
            _gameManager = this;
            _gameState = GameState.InMenu;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
    }

    void FixedUpdate()
    {
        if (_gameState == GameState.InWaveGame && _enemiesInScene.Count <= 0 && inWave)
        {
            StartCoroutine(_waveManager.IWaveChange());
        }
    }

    void OnEnable()
    {
        InputSystem.onEvent += DeviceTest;
    }

    public void OnDisable()
    {
        _gameManager = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        InputSystem.onEvent -= DeviceTest;
    }

    public void DeviceTest(InputEventPtr eventPtr, InputDevice device)
    {
        switch (device)
        {
            case Gamepad:
                _currentDevice = CurrentDevice.Gamepad;
                if (_gameState == GameState.InMenu && _sceneLoaded)
                {
                    if (EventSystem.current.currentSelectedGameObject == null)
                    {
                        _firstSelected.GetComponent<Selectable>().Select();
                    }
                }
                if (Cursor.visible)
                {
                    Cursor.visible = false;
                }
                break;
            case Keyboard:
                _currentDevice = CurrentDevice.Keyboard;
                if (!Cursor.visible)
                {
                    Cursor.visible = true;
                }
                break;
            case Mouse:
                _currentDevice = CurrentDevice.Keyboard;
                if (!Cursor.visible)
                {
                    Cursor.visible = true;
                }
                break;
            case Touchscreen:
                _currentDevice = CurrentDevice.Mobile;
                if (Cursor.visible)
                {
                    Cursor.visible = false;
                }
                break;
        }
        if (_currentDevice != CurrentDevice.Gamepad)
        {
            if (EventSystem.current.currentSelectedGameObject != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }

    public void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        switch (scene.name)
        {
            case "Menu":
                _gameState = GameState.InMenu;
                _versionDisplay.text = Application.version;
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                _sceneLoaded = true;
                break;
            case "WaveGame":
                _gameState = GameState.InWaveGame;
                _waveManager = new WaveManager(this, _waveManager);
                _waveManager._border = Instantiate(_borderPrefab);
                _waveManager._border.transform.position = Vector2.zero;
                _waveManager._border.transform.localScale = new Vector3(50f, 50f, 50f);
                _waveManager._asteroidGroup = new GameObject("AsteroidGroup");
                _waveManager._asteroidGroup.transform.position = Vector2.zero;
                _waveManager._asteroidGroup.transform.localScale = Vector3.one;
                for (int i = 0; i < Random.Range(5, 21); i++)
                {
                    GameObject asteroid = Instantiate(_asteroidPrefab);
                    asteroid.transform.position = new Vector3(Random.Range(-75f, 75f), Random.Range(-75f, 75f), Random.Range(200f, 50f));
                    asteroid.transform.rotation = Quaternion.Euler(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
                    asteroid.transform.localScale = Vector3.one * Random.Range(10f, 30f);
                    float randomColor = Random.Range(0.25f, 0.3f);
                    asteroid.GetComponent<MeshRenderer>().material.SetColor("_BaseColor", new Color(randomColor, randomColor, randomColor, 1f));
                    asteroid.transform.SetParent(_waveManager._asteroidGroup.transform);
                }
                if (_currentDevice == CurrentDevice.Keyboard)
                {
                    Cursor.SetCursor(_cursorSprite, new Vector2(_cursorSprite.width / 2, _cursorSprite.height / 2), CursorMode.Auto);
                }
                StartCoroutine(_waveManager.IWaveChange());
                break;
        }
    }

#endregion
#region Particles

    public static GameObject HitParticleEffect(Vector2 pos, float power)
    {
        GameObject particle = Instantiate(_gameManager._hitParticle);
        particle.transform.position = (Vector3)pos;
        var main = particle.GetComponent<ParticleSystem>().main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(_gameManager._hitParticle.GetComponent<ParticleSystem>().main.startSize.constantMin * power, _gameManager._hitParticle.GetComponent<ParticleSystem>().main.startSize.constantMax * power);
        main.startSize = new ParticleSystem.MinMaxCurve(_gameManager._hitParticle.GetComponent<ParticleSystem>().main.startSize.constantMin * Mathf.Clamp(power * 0.05f, 1f, 1.5f), _gameManager._hitParticle.GetComponent<ParticleSystem>().main.startSize.constantMax * Mathf.Clamp(power * 0.05f, 1f, 1.5f));
        var emission = particle.GetComponent<ParticleSystem>().emission;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(_gameManager._hitParticle.GetComponent<ParticleSystem>().emission.rateOverTime.constant * power);
        return particle;
    }

    public static GameObject BleedParticleEffect(Vector2 pos, float power, float size = 1)
    {
        GameObject particle = Instantiate(_gameManager._bloodParticle);
        particle.transform.position = (Vector3)pos;
        var main = particle.GetComponent<ParticleSystem>().main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(_gameManager._bloodParticle.GetComponent<ParticleSystem>().main.startSpeed.constantMin * power, _gameManager._bloodParticle.GetComponent<ParticleSystem>().main.startSpeed.constantMax * power);
        main.startSize = new ParticleSystem.MinMaxCurve(_gameManager._bloodParticle.GetComponent<ParticleSystem>().main.startSize.constantMin * power, _gameManager._bloodParticle.GetComponent<ParticleSystem>().main.startSize.constantMax *power);
        var emission = particle.GetComponent<ParticleSystem>().emission;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(_gameManager._bloodParticle.GetComponent<ParticleSystem>().emission.rateOverTime.constant * power);
        var shape = particle.GetComponent<ParticleSystem>().shape;
        shape.radius = shape.radius * size;
        return particle;
    }

#endregion
#region Random Functions

    public bool IsOnUI()
    {
        return EventSystem.current.IsPointerOverGameObject();
    }

    public void SelectButton(Selectable target)
    {
        target.Select();
    }

    public void Shake(GameObject target, int duration, float magnitude)
    {
        IEnumerator IShake()
        {
            for (int i = 0; i < duration; i++)
            {
                target.transform.position += (Vector3)Random.insideUnitCircle * magnitude;
                yield return new WaitForSeconds(0.05f);
            }
        }
        StartCoroutine(IShake());
    }



    public void GameStateChange(GameState state)
    {
        _gameState = state;
    }

    public void GameStateChange(int state)
    {
        _gameState = (GameState)state;
    }

    public void SceneChange(string scene)
    {
        _sceneLoaded = false;
        SceneManager.LoadScene(scene);
        StopAllCoroutines();
        _enemiesInScene.Clear();
    }

    public static float DirectionToAngle(Vector2 direction)
    {
        if (Mathf.Sign(direction.x) == 1)
        {
            return -Vector2.Angle(Vector2.up, direction);
        }
        else
        {
            return Vector2.Angle(Vector2.up, direction);
        }
        //return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
    }

    public void OpenLink(string link)
    {
        Application.OpenURL(link);
    }

    public void ExitGame()
    {
        if (Application.platform != RuntimePlatform.WebGLPlayer)
        {
            Application.Quit();
        }
    }
}
#endregion