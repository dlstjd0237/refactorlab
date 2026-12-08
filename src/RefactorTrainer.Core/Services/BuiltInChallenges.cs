using RefactorTrainer.Core.Models;

namespace RefactorTrainer.Core.Services;

/// <summary>
/// 코드로 정의된 내장 챌린지 모음. JSON 이스케이프 문제를 피하기 위해
/// 코드 스니펫은 raw string literal로 보관한다.
/// </summary>
public static class BuiltInChallenges
{
    // ─────────────────────────────────────────────────────────────
    //  최적화 (Optimization)
    // ─────────────────────────────────────────────────────────────

    private const string C1Before =
        """
        using UnityEngine;

        public class PlayerMover : MonoBehaviour
        {
            public float speed = 5f;

            void Update()
            {
                Rigidbody rb = GetComponent<Rigidbody>();
                float h = Input.GetAxis("Horizontal");
                float v = Input.GetAxis("Vertical");
                rb.velocity = new Vector3(h, 0f, v) * speed;
            }
        }
        """;

    private const string C1After =
        """
        using UnityEngine;

        public class PlayerMover : MonoBehaviour
        {
            public float speed = 5f;
            private Rigidbody _rb;

            void Awake()
            {
                _rb = GetComponent<Rigidbody>();
            }

            void Update()
            {
                float h = Input.GetAxis("Horizontal");
                float v = Input.GetAxis("Vertical");
                _rb.velocity = new Vector3(h, 0f, v) * speed;
            }
        }
        """;

    private const string C2Before =
        """
        using System.Collections.Generic;
        using System.Linq;
        using UnityEngine;

        public class EnemyRadar : MonoBehaviour
        {
            public Transform[] enemies;
            public float range = 10f;

            void Update()
            {
                List<Transform> inRange = new List<Transform>();
                foreach (var e in enemies)
                {
                    if (Vector3.Distance(transform.position, e.position) < range)
                        inRange.Add(e);
                }

                int alive = enemies.Where(e => e != null).Count();
                Debug.Log("In range: " + inRange.Count + " / alive " + alive);
            }
        }
        """;

    private const string C2After =
        """
        using System.Collections.Generic;
        using UnityEngine;

        public class EnemyRadar : MonoBehaviour
        {
            public Transform[] enemies;
            public float range = 10f;

            private readonly List<Transform> _inRange = new List<Transform>();

            void Update()
            {
                _inRange.Clear();
                float sqrRange = range * range;

                for (int i = 0; i < enemies.Length; i++)
                {
                    Transform e = enemies[i];
                    if (e == null) continue;
                    if ((transform.position - e.position).sqrMagnitude < sqrRange)
                        _inRange.Add(e);
                }
            }
        }
        """;

    private const string C3Before =
        """
        using UnityEngine;

        public class Gun : MonoBehaviour
        {
            public GameObject bulletPrefab;
            public Transform muzzle;

            public void Fire()
            {
                GameObject bullet = Instantiate(bulletPrefab, muzzle.position, muzzle.rotation);
                Destroy(bullet, 2f);
            }
        }
        """;

    private const string C3After =
        """
        using System.Collections;
        using System.Collections.Generic;
        using UnityEngine;

        public class Gun : MonoBehaviour
        {
            public GameObject bulletPrefab;
            public Transform muzzle;
            public int poolSize = 20;
            public float bulletLifetime = 2f;

            private readonly Queue<GameObject> _pool = new Queue<GameObject>();

            void Awake()
            {
                for (int i = 0; i < poolSize; i++)
                {
                    GameObject b = Instantiate(bulletPrefab);
                    b.SetActive(false);
                    _pool.Enqueue(b);
                }
            }

            public void Fire()
            {
                if (_pool.Count == 0) return;

                GameObject bullet = _pool.Dequeue();
                bullet.transform.SetPositionAndRotation(muzzle.position, muzzle.rotation);
                bullet.SetActive(true);
                StartCoroutine(ReturnAfter(bullet, bulletLifetime));
            }

            // 원본의 '2초 뒤 자동 소멸'에 대응: 총알을 파괴하지 않고
            // 수명이 끝나면 비활성화해 풀로 반납한다(활성 총알은 풀에 남기지 않는다).
            private IEnumerator ReturnAfter(GameObject bullet, float delay)
            {
                yield return new WaitForSeconds(delay);
                bullet.SetActive(false);
                _pool.Enqueue(bullet);
            }
        }
        """;

    // ─────────────────────────────────────────────────────────────
    //  가독성 (Readability)
    // ─────────────────────────────────────────────────────────────

    private const string C4Before =
        """
        public class DamageHandler
        {
            public void Apply(Unit unit, int amount)
            {
                if (unit != null)
                {
                    if (unit.IsAlive)
                    {
                        if (amount > 0)
                        {
                            unit.Health -= amount;
                            if (unit.Health <= 0)
                            {
                                unit.Die();
                            }
                        }
                    }
                }
            }
        }
        """;

    private const string C4After =
        """
        public class DamageHandler
        {
            public void Apply(Unit unit, int amount)
            {
                if (unit == null) return;
                if (!unit.IsAlive) return;
                if (amount <= 0) return;

                unit.Health -= amount;
                if (unit.Health <= 0)
                    unit.Die();
            }
        }
        """;

    private const string C5Before =
        """
        using UnityEngine;

        public class P : MonoBehaviour
        {
            void Update()
            {
                float x = Time.deltaTime * 5;
                transform.Translate(0, 0, x);

                if (transform.position.z > 100)
                {
                    Destroy(gameObject);
                }
            }
        }
        """;

    private const string C5After =
        """
        using UnityEngine;

        public class ForwardMover : MonoBehaviour
        {
            private const float MoveSpeed = 5f;
            private const float DespawnDistance = 100f;

            void Update()
            {
                float step = Time.deltaTime * MoveSpeed;
                transform.Translate(0f, 0f, step);

                if (transform.position.z > DespawnDistance)
                {
                    Destroy(gameObject);
                }
            }
        }
        """;

    private const string C6Before =
        """
        using UnityEngine;

        public class PlayerController : MonoBehaviour
        {
            public float speed = 5f;
            public AudioClip stepClip;
            private Animator _animator;
            private AudioSource _audio;

            void Update()
            {
                float h = Input.GetAxis("Horizontal");
                float v = Input.GetAxis("Vertical");
                Vector3 move = new Vector3(h, 0f, v);
                transform.Translate(move * speed * Time.deltaTime);

                if (move.magnitude > 0.1f)
                {
                    _animator.SetBool("Walking", true);
                    if (!_audio.isPlaying)
                        _audio.PlayOneShot(stepClip);
                }
                else
                {
                    _animator.SetBool("Walking", false);
                }
            }
        }
        """;

    private const string C6After =
        """
        using UnityEngine;

        public class PlayerController : MonoBehaviour
        {
            public float speed = 5f;
            public AudioClip stepClip;
            private Animator _animator;
            private AudioSource _audio;

            void Update()
            {
                Vector3 move = ReadInput();
                HandleMovement(move);
                UpdateAnimation(move);
            }

            private Vector3 ReadInput()
            {
                float h = Input.GetAxis("Horizontal");
                float v = Input.GetAxis("Vertical");
                return new Vector3(h, 0f, v);
            }

            private void HandleMovement(Vector3 move)
            {
                transform.Translate(move * speed * Time.deltaTime);
            }

            private void UpdateAnimation(Vector3 move)
            {
                bool walking = move.magnitude > 0.1f;
                _animator.SetBool("Walking", walking);
                if (walking)
                    PlayFootsteps();
            }

            private void PlayFootsteps()
            {
                if (!_audio.isPlaying)
                    _audio.PlayOneShot(stepClip);
            }
        }
        """;

    // ─────────────────────────────────────────────────────────────
    //  구조 / 설계 (Architecture)
    // ─────────────────────────────────────────────────────────────

    private const string C7Before =
        """
        using UnityEngine;

        public class Player : MonoBehaviour
        {
            public int health = 100;
            public int score = 0;

            public void TakeDamage(int amount)
            {
                health -= amount;
            }

            public void AddScore(int points)
            {
                score += points;
            }

            public void SaveToDisk()
            {
                PlayerPrefs.SetInt("health", health);
                PlayerPrefs.SetInt("score", score);
                PlayerPrefs.Save();
            }

            public void UpdateHud()
            {
                GameObject.Find("HealthText").GetComponent<UnityEngine.UI.Text>().text = "HP: " + health;
                GameObject.Find("ScoreText").GetComponent<UnityEngine.UI.Text>().text = "Score: " + score;
            }
        }
        """;

    private const string C7After =
        """
        using UnityEngine;
        using UnityEngine.UI;

        public class Player : MonoBehaviour
        {
            public int Health { get; private set; } = 100;
            public int Score { get; private set; } = 0;

            public void TakeDamage(int amount) => Health -= amount;
            public void AddScore(int points) => Score += points;
        }

        public class PlayerSaveService
        {
            public void Save(Player player)
            {
                PlayerPrefs.SetInt("health", player.Health);
                PlayerPrefs.SetInt("score", player.Score);
                PlayerPrefs.Save();
            }
        }

        public class PlayerHud : MonoBehaviour
        {
            public Text healthText;
            public Text scoreText;

            public void Refresh(Player player)
            {
                healthText.text = "HP: " + player.Health;
                scoreText.text = "Score: " + player.Score;
            }
        }
        """;

    private const string C8Before =
        """
        using UnityEngine;

        public enum EnemyType { Grunt, Archer, Boss }

        public class Enemy : MonoBehaviour
        {
            public EnemyType type;

            public int GetDamage()
            {
                switch (type)
                {
                    case EnemyType.Grunt:
                        return 5;
                    case EnemyType.Archer:
                        return 8;
                    case EnemyType.Boss:
                        return 25;
                    default:
                        return 0;
                }
            }
        }
        """;

    private const string C8After =
        """
        using UnityEngine;

        public abstract class Enemy : MonoBehaviour
        {
            public abstract int GetDamage();
        }

        public class Grunt : Enemy
        {
            public override int GetDamage() => 5;
        }

        public class Archer : Enemy
        {
            public override int GetDamage() => 8;
        }

        public class Boss : Enemy
        {
            public override int GetDamage() => 25;
        }
        """;

    private const string C9Before =
        """
        using UnityEngine;

        public class Health : MonoBehaviour
        {
            public HealthBar healthBar;
            public AudioManager audioManager;
            public int current = 100;

            public void TakeDamage(int amount)
            {
                current -= amount;
                healthBar.SetValue(current);
                audioManager.PlayHurt();
                if (current <= 0)
                    GameManager.Instance.GameOver();
            }
        }
        """;

    private const string C9After =
        """
        using System;
        using UnityEngine;

        public class Health : MonoBehaviour
        {
            public int current = 100;

            public event Action<int> HealthChanged;
            public event Action Died;

            public void TakeDamage(int amount)
            {
                current -= amount;
                HealthChanged?.Invoke(current);
                if (current <= 0)
                    Died?.Invoke();
            }
        }
        """;

    // ── 최적화 (추가) ────────────────────────────────────────────

    private const string C10Before =
        """
        using UnityEngine;

        public class Hitbox : MonoBehaviour
        {
            void OnTriggerEnter(Collider other)
            {
                if (other.gameObject.tag == "Enemy")
                {
                    Debug.Log("Hit enemy");
                }
            }
        }
        """;

    private const string C10After =
        """
        using UnityEngine;

        public class Hitbox : MonoBehaviour
        {
            void OnTriggerEnter(Collider other)
            {
                if (other.CompareTag("Enemy"))
                {
                    Debug.Log("Hit enemy");
                }
            }
        }
        """;

    private const string C11Before =
        """
        using UnityEngine;

        public class ScoreBoard : MonoBehaviour
        {
            public int[] scores;

            public string BuildReport()
            {
                string result = "";
                for (int i = 0; i < scores.Length; i++)
                {
                    result += "Player " + i + ": " + scores[i] + "\n";
                }
                return result;
            }
        }
        """;

    private const string C11After =
        """
        using System.Text;
        using UnityEngine;

        public class ScoreBoard : MonoBehaviour
        {
            public int[] scores;

            public string BuildReport()
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < scores.Length; i++)
                {
                    sb.Append("Player ").Append(i).Append(": ").Append(scores[i]).Append('\n');
                }
                return sb.ToString();
            }
        }
        """;

    // ── 가독성 (추가) ────────────────────────────────────────────

    private const string C12Before =
        """
        public class AccessControl
        {
            public bool CanEnter(int age, bool hasTicket)
            {
                if (age >= 18 && hasTicket)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }
        """;

    private const string C12After =
        """
        public class AccessControl
        {
            public bool CanEnter(int age, bool hasTicket)
            {
                return age >= 18 && hasTicket;
            }
        }
        """;

    private const string C13Before =
        """
        using UnityEngine;

        public class Spawner : MonoBehaviour
        {
            private float _t;

            public void Tick(float dt)
            {
                // t를 누적하고 1초가 지나면 적을 스폰한다
                _t += dt;
                if (_t > 1f)
                {
                    _t = 0f;
                    Spawn();
                }
            }

            private void Spawn() { }
        }
        """;

    private const string C13After =
        """
        using UnityEngine;

        public class Spawner : MonoBehaviour
        {
            private const float SpawnInterval = 1f;
            private float _timeSinceLastSpawn;

            public void Tick(float deltaTime)
            {
                _timeSinceLastSpawn += deltaTime;
                if (_timeSinceLastSpawn > SpawnInterval)
                {
                    _timeSinceLastSpawn = 0f;
                    Spawn();
                }
            }

            private void Spawn() { }
        }
        """;

    // ── 구조 (추가) ──────────────────────────────────────────────

    private const string C14Before =
        """
        using UnityEngine;

        public class Turret : MonoBehaviour
        {
            private GameManager _gm;

            void Start()
            {
                _gm = FindObjectOfType<GameManager>();
            }

            public void Score()
            {
                _gm.AddScore(10);
            }
        }
        """;

    private const string C14After =
        """
        using UnityEngine;

        public class Turret : MonoBehaviour
        {
            [SerializeField] private GameManager _gm;

            public void Score()
            {
                _gm.AddScore(10);
            }
        }
        """;

    private const string C15Before =
        """
        public class EmailSender
        {
            public void Send(string msg) { }
        }

        public class Notifier
        {
            private EmailSender _sender = new EmailSender();

            public void Notify(string msg)
            {
                _sender.Send(msg);
            }
        }
        """;

    private const string C15After =
        """
        public interface IMessageSender
        {
            void Send(string msg);
        }

        public class EmailSender : IMessageSender
        {
            public void Send(string msg) { }
        }

        public class Notifier
        {
            private readonly IMessageSender _sender;

            public Notifier(IMessageSender sender)
            {
                _sender = sender;
            }

            public void Notify(string msg)
            {
                _sender.Send(msg);
            }
        }
        """;

    // ── 안전성 / 버그 ────────────────────────────────────────────

    private const string C16Before =
        """
        using UnityEngine;

        public class Door : MonoBehaviour
        {
            public void Open(GameObject key)
            {
                if (key.name == "GoldKey")
                {
                    Debug.Log("Opened");
                }
            }
        }
        """;

    private const string C16After =
        """
        using UnityEngine;

        public class Door : MonoBehaviour
        {
            public void Open(GameObject key)
            {
                if (key == null) return;

                if (key.name == "GoldKey")
                {
                    Debug.Log("Opened");
                }
            }
        }
        """;

    private const string C17Before =
        """
        public class Stats
        {
            public float Average(int total, int count)
            {
                return total / count;
            }
        }
        """;

    private const string C17After =
        """
        public class Stats
        {
            public float Average(int total, int count)
            {
                if (count == 0) return 0f;
                return (float)total / count;
            }
        }
        """;

    private const string C18Before =
        """
        using System.Collections.Generic;

        public class Inventory
        {
            public List<int> items = new List<int>();

            public void RemoveExpired(List<int> expired)
            {
                foreach (int id in items)
                {
                    if (expired.Contains(id))
                        items.Remove(id);
                }
            }
        }
        """;

    private const string C18After =
        """
        using System.Collections.Generic;

        public class Inventory
        {
            public List<int> items = new List<int>();

            public void RemoveExpired(List<int> expired)
            {
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    if (expired.Contains(items[i]))
                        items.RemoveAt(i);
                }
            }
        }
        """;

    private const string C19Before =
        """
        using UnityEngine;

        public class Mover : MonoBehaviour
        {
            public float target;

            public bool Arrived()
            {
                return transform.position.x == target;
            }
        }
        """;

    private const string C19After =
        """
        using UnityEngine;

        public class Mover : MonoBehaviour
        {
            public float target;

            public bool Arrived()
            {
                return Mathf.Approximately(transform.position.x, target);
            }
        }
        """;

    // ── 자료구조 / 메모리 ────────────────────────────────────────

    private const string C20Before =
        """
        using System.Collections.Generic;

        public class Dedup
        {
            public List<int> Unique(List<int> input)
            {
                List<int> seen = new List<int>();
                foreach (int x in input)
                {
                    if (!seen.Contains(x))
                        seen.Add(x);
                }
                return seen;
            }
        }
        """;

    private const string C20After =
        """
        using System.Collections.Generic;

        public class Dedup
        {
            public List<int> Unique(List<int> input)
            {
                HashSet<int> seen = new HashSet<int>();
                List<int> result = new List<int>();
                foreach (int x in input)
                {
                    if (seen.Add(x))
                        result.Add(x);
                }
                return result;
            }
        }
        """;

    private const string C21Before =
        """
        using System.Collections.Generic;

        public class Enemy
        {
            public int id;
            public int hp;
        }

        public class EnemyDb
        {
            private List<Enemy> _enemies = new List<Enemy>();

            public Enemy Find(int id)
            {
                foreach (Enemy e in _enemies)
                {
                    if (e.id == id)
                        return e;
                }
                return null;
            }
        }
        """;

    private const string C21After =
        """
        using System.Collections.Generic;

        public class Enemy
        {
            public int id;
            public int hp;
        }

        public class EnemyDb
        {
            private readonly Dictionary<int, Enemy> _enemies = new Dictionary<int, Enemy>();

            public Enemy Find(int id)
            {
                _enemies.TryGetValue(id, out Enemy e);
                return e;
            }
        }
        """;

    private const string C22Before =
        """
        using System.Collections;

        public class IntStack
        {
            private ArrayList _items = new ArrayList();

            public void Push(int value)
            {
                _items.Add(value);
            }

            public int Pop()
            {
                int last = (int)_items[_items.Count - 1];
                _items.RemoveAt(_items.Count - 1);
                return last;
            }
        }
        """;

    private const string C22After =
        """
        using System.Collections.Generic;

        public class IntStack
        {
            private readonly Stack<int> _items = new Stack<int>();

            public void Push(int value)
            {
                _items.Push(value);
            }

            public int Pop()
            {
                return _items.Pop();
            }
        }
        """;

    /// <summary>원문(한국어) 내장 문제.</summary>
    public static IReadOnlyList<Challenge> Source { get; } = BuildAll();

    private static (string Language, IReadOnlyList<Challenge> List)? _localized;

    /// <summary>지금 UI 언어로 옮긴 내장 문제(번역이 없는 칸은 원문).</summary>
    public static IReadOnlyList<Challenge> All
    {
        get
        {
            if (_localized is not { } cached || cached.Language != Localization.Loc.Current)
                _localized = cached = (Localization.Loc.Current, Source.Select(Localization.Loc.LocalizeBuiltIn).ToList());
            return cached.List;
        }
    }

    private static List<Challenge> BuildAll() => new()
    {
        new Challenge
        {
            Id = "opt-getcomponent-cache",
            Mode = ModeInfo.Optimization,
            Theme = "GetComponent 캐싱",
            Title = "Update에서 매 프레임 GetComponent 호출",
            Difficulty = "Easy",
            Summary = "매 프레임 GetComponent를 호출하는 대신 컴포넌트를 한 번만 캐싱하세요.",
            Description =
                "이 스크립트는 Update()에서 매 프레임마다 GetComponent<Rigidbody>()를 호출합니다.\n" +
                "GetComponent는 내부적으로 컴포넌트 목록을 탐색하므로 매 프레임 호출하면 불필요한 비용이 발생합니다.\n\n" +
                "목표: Rigidbody를 한 번만 가져와 필드에 캐싱하고, Update에서는 캐싱된 참조만 사용하세요.",
            BeforeCode = C1Before,
            ReferenceSolution = C1After,
            Rubric =
                "핵심: (1) Rigidbody를 Awake/Start에서 한 번만 GetComponent로 가져와 필드에 저장한다. " +
                "(2) Update에서는 캐싱된 필드를 사용하고 GetComponent를 호출하지 않는다. " +
                "동작이 원본과 동일하게 유지되는지도 본다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "cache-in-awake-start",
                    Title = "컴포넌트를 Awake/Start에서 캐싱",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 60,
                    GoodPatternRegexes = { @"(Awake|Start)\s*\(\s*\)\s*\{[\s\S]*?GetComponent" },
                    GoodFeedback = "✅ 컴포넌트를 Awake/Start에서 한 번만 가져와 캐싱했습니다.",
                    MissFeedback = "⚠️ Awake/Start에서 GetComponent로 컴포넌트를 캐싱하는 코드가 보이지 않습니다.",
                    Principle =
                        "GetComponent는 게임오브젝트에 붙은 컴포넌트들을 순회하며 타입을 매칭하는 탐색 비용이 있습니다. " +
                        "참조는 한 번 구해 두면 변하지 않으므로, 초기화 시점(Awake/Start)에 한 번만 호출해 필드에 저장하면 매 프레임의 탐색 비용이 사라집니다."
                },
                new DetectionRule
                {
                    Id = "no-per-frame-getcomponent",
                    Title = "매 프레임 지역변수로 컴포넌트 획득 금지",
                    Kind = RuleKind.RemoveAntiPattern,
                    Weight = 40,
                    AntiPatternRegexes = { @"Rigidbody\s+\w+\s*=\s*GetComponent" },
                    GoodFeedback = "✅ Update 안에서 매번 컴포넌트를 새로 받아오던 코드를 제거했습니다.",
                    MissFeedback = "⚠️ 아직 메서드 안에서 'Rigidbody rb = GetComponent...' 형태로 매번 가져오고 있습니다.",
                    Principle =
                        "매 프레임(초당 수십~수백 회) 반복되는 Update에서의 작은 비용은 누적되어 프레임 시간을 갉아먹습니다. " +
                        "변하지 않는 참조를 반복 조회하지 않는 것이 핫 패스 최적화의 기본입니다."
                }
            }
        },

        new Challenge
        {
            Id = "opt-update-allocations",
            Mode = ModeInfo.Optimization,
            Theme = "GC 할당 줄이기",
            Title = "Update에서 매 프레임 메모리 할당",
            Difficulty = "Medium",
            Summary = "매 프레임 new 컬렉션·LINQ·거리 계산을 제거해 GC 압력과 CPU 비용을 줄이세요.",
            Description =
                "이 EnemyRadar는 Update()에서 매 프레임 새 List를 할당하고, LINQ(.Where().Count())로 카운트하며,\n" +
                "Vector3.Distance(제곱근 포함)로 거리를 비교하고, 매 프레임 문자열을 연결해 Debug.Log를 찍습니다.\n\n" +
                "목표: 리스트를 필드로 재사용(.Clear()), LINQ 제거, sqrMagnitude로 거리 비교, 핫 패스의 GC 할당 제거.",
            BeforeCode = C2Before,
            ReferenceSolution = C2After,
            Rubric =
                "핵심: (1) 매 프레임 new List 대신 필드로 둔 리스트를 .Clear()로 재사용한다. " +
                "(2) 핫 루프에서 LINQ(.Where/.Count())를 쓰지 않는다(LINQ는 델리게이트/이터레이터 할당 유발). " +
                "(3) 거리 '비교'는 sqrMagnitude로(제곱근 회피). (4) 매 프레임 문자열 연결 로그 같은 불필요 할당을 줄인다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "reuse-list-clear",
                    Title = "리스트 재사용(.Clear())",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 30,
                    GoodPatternRegexes = { @"\.Clear\s*\(\s*\)" },
                    GoodFeedback = "✅ 매 프레임 새 리스트를 만드는 대신 .Clear()로 재사용했습니다.",
                    MissFeedback = "⚠️ 리스트를 재사용(.Clear())하는 코드가 보이지 않습니다. 매 프레임 new List는 GC 쓰레기를 만듭니다.",
                    Principle =
                        "참조 타입을 매 프레임 new로 만들면 그만큼 GC가 수거해야 할 쓰레기가 쌓이고, " +
                        "이는 주기적인 GC 스파이크(프레임 끊김)로 이어집니다. 컬렉션을 한 번 할당해 두고 Clear로 비워 재사용하면 할당이 0이 됩니다."
                },
                new DetectionRule
                {
                    Id = "list-as-field",
                    Title = "리스트를 필드로 보관",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 25,
                    GoodPatternRegexes = { @"(private|protected|readonly)[\w\s]*List<\w+>\s+\w+\s*=" },
                    GoodFeedback = "✅ 재사용할 리스트를 필드로 선언했습니다.",
                    MissFeedback = "⚠️ 재사용 리스트를 필드로 보관하지 않았습니다. 지역 변수로 두면 매 프레임 다시 할당됩니다.",
                    Principle =
                        "재사용하려면 수명이 메서드보다 길어야 하므로 인스턴스 필드로 올려야 합니다. " +
                        "수명/소유권을 어디에 둘지 결정하는 것이 할당 최적화의 출발점입니다."
                },
                new DetectionRule
                {
                    Id = "no-linq-hotpath",
                    Title = "핫 루프에서 LINQ 미사용",
                    Kind = RuleKind.RemoveAntiPattern,
                    Weight = 25,
                    AntiPatternRegexes = { @"\.Where\s*\(", @"\.Count\s*\(\s*\)", @"\.Select\s*\(", @"\.Any\s*\(", @"\.ToList\s*\(" },
                    GoodFeedback = "✅ 핫 패스에서 LINQ를 제거하고 일반 루프로 바꿨습니다.",
                    MissFeedback = "⚠️ 아직 LINQ(.Where/.Count() 등)를 사용 중입니다. 매 프레임 호출되는 코드에서는 피하세요.",
                    Principle =
                        "LINQ는 람다 델리게이트와 이터레이터(enumerator) 객체를 할당합니다. 한 번이면 무시할 만하지만 " +
                        "Update처럼 매 프레임 돌면 박싱/할당이 누적됩니다. for 루프는 할당 없이 같은 일을 합니다."
                },
                new DetectionRule
                {
                    Id = "use-sqr-magnitude",
                    Title = "거리 비교에 sqrMagnitude 사용",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 20,
                    GoodPatternRegexes = { @"sqrMagnitude" },
                    GoodFeedback = "✅ 거리 비교를 sqrMagnitude(제곱 비교)로 바꿨습니다.",
                    MissFeedback = "⚠️ 거리 '비교'에 Vector3.Distance를 쓰면 매번 제곱근을 계산합니다. sqrMagnitude로 비교하세요.",
                    Principle =
                        "Vector3.Distance는 내부에서 sqrt(제곱근)를 호출합니다. 두 거리의 '대소만' 비교한다면 양변을 제곱한 채 비교해도 결과가 같으므로, " +
                        "range*range와 sqrMagnitude를 비교해 비싼 제곱근 연산을 통째로 생략할 수 있습니다."
                }
            }
        },

        new Challenge
        {
            Id = "opt-object-pooling",
            Mode = ModeInfo.Optimization,
            Theme = "오브젝트 풀링",
            Title = "총알을 매번 Instantiate / Destroy",
            Difficulty = "Hard",
            Summary = "발사할 때마다 Instantiate/Destroy 하는 대신 오브젝트 풀로 재사용하세요.",
            Description =
                "Gun.Fire()는 발사할 때마다 총알을 Instantiate하고 2초 뒤 Destroy합니다.\n" +
                "Instantiate/Destroy는 메모리 할당·해제와 GC를 유발해, 연사 시 프레임 끊김의 주범이 됩니다.\n\n" +
                "목표: 미리 만들어 둔 총알을 풀(Queue 등)에 보관하고, 발사 시 꺼내 SetActive(true)로 켜고,\n" +
                "수명이 끝나면(원본의 2초) 파괴하지 않고 SetActive(false)로 비활성화해 풀로 '반납'하여 재사용하세요.\n" +
                "주의: 비행 중(활성)인 총알을 다시 풀에서 꺼내 쓰지 않도록 활성/비활성 상태를 구분해야 합니다.",
            BeforeCode = C3Before,
            ReferenceSolution = C3After,
            Rubric =
                "핵심: (1) 발사 시점의 Destroy 호출을 없앤다. (2) 총알 인스턴스를 컬렉션(Queue/Stack/List)에 담아 재사용한다. " +
                "(3) 발사 시 SetActive(true)로 켜고, 원본의 2초 수명이 끝나면 SetActive(false)로 비활성화해 풀로 반납한다(파괴하지 않음). " +
                "(4) 활성 총알을 곧바로 풀에 다시 넣어 '비행 중인데 다시 꺼내 쓰는' 일이 없어야 한다(풀링 불변식 유지). " +
                "미리 풀을 채우는 초기화가 있으면 가산점. 원본의 2초 수명 동작이 보존되는지도 본다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "no-destroy-on-fire",
                    Title = "발사 시 Destroy 제거",
                    Kind = RuleKind.RemoveAntiPattern,
                    Weight = 35,
                    AntiPatternRegexes = { @"Destroy\s*\(" },
                    GoodFeedback = "✅ Destroy 호출을 제거했습니다. 풀링의 핵심은 파괴하지 않고 재사용하는 것입니다.",
                    MissFeedback = "⚠️ 아직 Destroy를 호출하고 있습니다. 풀링에서는 오브젝트를 파괴하지 않습니다.",
                    Principle =
                        "Destroy는 객체를 관리 힙에서 떼어내 GC 대상으로 만들고, 다음 Instantiate는 다시 메모리를 할당합니다. " +
                        "이 할당/해제 사이클이 GC 스파이크의 원인입니다. 재사용하면 사이클 자체가 사라집니다."
                },
                new DetectionRule
                {
                    Id = "use-pool-collection",
                    Title = "오브젝트 풀(컬렉션) 사용",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 35,
                    GoodPatternRegexes = { @"new\s+(Queue|Stack|List)<" },
                    GoodFeedback = "✅ 재사용할 오브젝트를 담는 풀 컬렉션을 도입했습니다.",
                    MissFeedback = "⚠️ 오브젝트를 보관·재사용할 풀(Queue/Stack/List)이 보이지 않습니다.",
                    Principle =
                        "풀은 '비싼 생성 비용을 미리 한 번 치르고, 런타임에는 빌려주고 돌려받기만 한다'는 아이디어입니다. " +
                        "Queue/Stack에 비활성 오브젝트를 모아 두면 O(1)로 꺼내 재사용할 수 있습니다."
                },
                new DetectionRule
                {
                    Id = "toggle-setactive",
                    Title = "SetActive로 재사용",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 30,
                    GoodPatternRegexes = { @"SetActive\s*\(" },
                    GoodFeedback = "✅ SetActive로 오브젝트를 켜고 끄며 재사용하도록 바꿨습니다.",
                    MissFeedback = "⚠️ SetActive(true/false)로 활성/비활성을 토글하는 재사용 코드가 보이지 않습니다.",
                    Principle =
                        "SetActive는 객체를 파괴하지 않고 렌더/업데이트 대상에서만 제외합니다. 생성·파괴 비용 없이 화면에서 숨기고 다시 꺼낼 수 있어 풀링과 잘 맞습니다."
                }
            }
        },

        new Challenge
        {
            Id = "read-guard-clauses",
            Mode = ModeInfo.Readability,
            Theme = "가드 클로즈",
            Title = "깊게 중첩된 if 피라미드",
            Difficulty = "Easy",
            Summary = "여러 겹 중첩된 if를 조기 반환(가드 클로즈)으로 평탄화하세요.",
            Description =
                "Apply 메서드가 if를 4단계까지 중첩(화살표 안티패턴)하고 있어 핵심 로직이 깊숙이 숨어 있습니다.\n\n" +
                "목표: 유효하지 않은 경우를 메서드 앞쪽에서 먼저 걸러 return하는 '가드 클로즈'로 바꿔, 본문 들여쓰기를 줄이고 핵심 로직을 한눈에 보이게 하세요.",
            BeforeCode = C4Before,
            ReferenceSolution = C4After,
            Rubric =
                "핵심: (1) 전제 조건을 if(...) return; 형태의 가드 클로즈로 앞쪽에서 처리한다. " +
                "(2) 깊은 중첩(특히 unit != null로 전체를 감싸는 구조)을 제거해 본문이 평탄해진다. 동작(데미지/사망 처리)은 동일하게 유지한다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "use-early-return",
                    Title = "조기 반환으로 평탄화",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 50,
                    GoodPatternRegexes = { @"\)\s*return\s*;" },
                    GoodFeedback = "✅ if(...) return; 형태의 가드 클로즈로 조건을 앞에서 걸러냈습니다.",
                    MissFeedback = "⚠️ 조기 반환(가드 클로즈)이 보이지 않습니다. 전제 조건은 앞에서 return으로 처리하세요.",
                    Principle =
                        "가드 클로즈는 '예외/무효 케이스를 먼저 탈출시키고 정상 흐름만 남기는' 패턴입니다. " +
                        "중첩 깊이를 줄여 각 줄에서 '여기까지 왔다면 무엇이 보장되는가'를 추적하기 쉬워지고, 인지 부하가 크게 낮아집니다."
                },
                new DetectionRule
                {
                    Id = "remove-positive-wrapping",
                    Title = "전체를 감싸는 중첩 if 제거",
                    Kind = RuleKind.RemoveAntiPattern,
                    Weight = 50,
                    AntiPatternRegexes = { @"if\s*\(\s*unit\s*!=\s*null\s*\)" },
                    GoodFeedback = "✅ 'unit != null'로 본문 전체를 감싸던 바깥 중첩을 제거했습니다.",
                    MissFeedback = "⚠️ 아직 'if (unit != null) { ... }'로 본문 전체를 감싸고 있습니다. 조건을 뒤집어 먼저 return 하세요.",
                    Principle =
                        "정상 조건으로 전체를 감싸면 들여쓰기가 깊어지고 else가 멀어집니다. 조건을 부정해(unit == null) 먼저 탈출하면 " +
                        "본문은 '유효한 경우'만 다루게 되어 구조가 선형적으로 읽힙니다."
                }
            }
        },

        new Challenge
        {
            Id = "read-naming-magic-numbers",
            Mode = ModeInfo.Readability,
            Theme = "네이밍 & 매직 넘버",
            Title = "의미 없는 이름과 하드코딩된 숫자",
            Difficulty = "Easy",
            Summary = "클래스/변수 이름을 의미 있게 바꾸고 매직 넘버를 이름 있는 상수로 추출하세요.",
            Description =
                "클래스 이름이 P, 변수가 x이고, 5와 100 같은 숫자가 코드에 그대로 박혀 있습니다.\n" +
                "이 숫자들이 무엇을 뜻하는지 코드만 봐서는 알 수 없습니다.\n\n" +
                "목표: 클래스/변수에 의도를 드러내는 이름을 주고, 매직 넘버를 const(MoveSpeed, DespawnDistance 등)로 추출하세요.",
            BeforeCode = C5Before,
            ReferenceSolution = C5After,
            Rubric =
                "핵심: (1) 5, 100 같은 매직 넘버를 의미 있는 이름의 const로 추출한다. (2) 코드 안에 숫자 리터럴을 직접 쓰지 않는다. " +
                "(3) 클래스 P, 변수 x 같은 무의미한 이름을 역할이 드러나는 이름으로 바꾼다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "extract-constants",
                    Title = "매직 넘버를 이름 있는 상수로 추출",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 40,
                    GoodPatternRegexes = { @"const\s+\w+\s+\w+\s*=" },
                    GoodFeedback = "✅ 숫자를 이름 있는 const로 추출했습니다.",
                    MissFeedback = "⚠️ const로 추출한 상수가 보이지 않습니다. 5, 100이 무엇인지 이름으로 설명하세요.",
                    Principle =
                        "이름 있는 상수는 '5가 무엇인지'를 코드가 스스로 설명하게 만듭니다(자기문서화). " +
                        "또한 값이 여러 곳에 흩어지지 않으므로 변경 지점이 한 곳으로 모여 수정 안전성이 올라갑니다."
                },
                new DetectionRule
                {
                    Id = "no-magic-literals",
                    Title = "매직 넘버 직접 사용 제거",
                    Kind = RuleKind.RemoveAntiPattern,
                    Weight = 30,
                    AntiPatternRegexes = { @">\s*100\b", @"\*\s*5\b" },
                    GoodFeedback = "✅ 코드 본문에서 매직 넘버를 직접 쓰지 않고 상수로 대체했습니다.",
                    MissFeedback = "⚠️ 아직 '* 5'나 '> 100' 같은 숫자 리터럴이 로직에 직접 박혀 있습니다.",
                    Principle =
                        "로직에 박힌 리터럴은 의미를 숨기고, 같은 값이 여러 곳에 복제되면 한 곳만 고쳐 버그가 생깁니다. " +
                        "리터럴을 상수 참조로 바꾸면 의미와 단일 출처(single source of truth)를 동시에 얻습니다."
                },
                new DetectionRule
                {
                    Id = "meaningful-names",
                    Title = "의미 있는 이름 사용",
                    Kind = RuleKind.RemoveAntiPattern,
                    Weight = 30,
                    AntiPatternRegexes = { @"class\s+P\b", @"\bfloat\s+x\b" },
                    GoodFeedback = "✅ 무의미한 이름(P, x)을 역할이 드러나는 이름으로 바꿨습니다.",
                    MissFeedback = "⚠️ 클래스 P, 변수 x처럼 의미 없는 이름이 남아 있습니다.",
                    Principle =
                        "좋은 이름은 주석 없이도 의도를 전달합니다. 읽는 사람이 'x가 뭐지?'를 추적하지 않아도 되면 코드 전체의 이해 속도가 빨라집니다."
                }
            }
        },

        new Challenge
        {
            Id = "read-long-method",
            Mode = ModeInfo.Readability,
            Theme = "긴 메서드 분해",
            Title = "한 메서드가 너무 많은 일을 한다",
            Difficulty = "Medium",
            Summary = "입력·이동·애니메이션·사운드를 한 Update에서 다 처리하는 메서드를 역할별로 분해하세요.",
            Description =
                "Update() 하나가 입력 읽기, 이동, 애니메이션 갱신, 발소리 재생을 전부 처리합니다.\n" +
                "한 메서드가 여러 책임을 가지면 읽기 어렵고 수정 시 영향 범위를 가늠하기 힘듭니다.\n\n" +
                "목표: 각 책임을 의도가 드러나는 private 메서드(ReadInput, HandleMovement, UpdateAnimation 등)로 분해하고, Update는 흐름만 보여 주게 만드세요.",
            BeforeCode = C6Before,
            ReferenceSolution = C6After,
            Rubric =
                "핵심: (1) 입력/이동/애니메이션/사운드를 각각의 private 메서드로 분해한다. (2) Update는 그 메서드들을 호출하는 '목차'처럼 짧아진다. " +
                "(3) 조건(walking 여부)에 이름을 붙여 의도를 드러내면 가산점. 동작은 동일하게 유지한다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "extract-private-methods",
                    Title = "역할별 private 메서드로 분해",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 70,
                    GoodPatternRegexes = { @"private\s+[\w<>\[\]]+\s+\w+\s*\([^)]*\)\s*\{" },
                    GoodFeedback = "✅ 책임을 별도의 private 메서드로 분해했습니다.",
                    MissFeedback = "⚠️ 책임을 나눈 private 메서드가 보이지 않습니다. Update가 여전히 모든 일을 직접 하고 있습니다.",
                    Principle =
                        "한 메서드는 '한 가지 추상화 수준의 한 가지 일'만 하는 것이 이상적입니다. 책임을 이름 있는 메서드로 분리하면 " +
                        "Update는 '무엇을 하는지'(목차)만 보여 주고, 각 메서드는 '어떻게 하는지'를 담당해 읽기/수정/테스트가 쉬워집니다."
                },
                new DetectionRule
                {
                    Id = "name-the-condition",
                    Title = "조건에 이름 붙이기",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 30,
                    GoodPatternRegexes = { @"bool\s+\w+\s*=" },
                    GoodFeedback = "✅ 의미 있는 bool 변수로 조건의 의도를 드러냈습니다.",
                    MissFeedback = "⚠️ 'move.magnitude > 0.1f'가 무엇을 뜻하는지 이름 붙은 변수(예: bool walking)로 설명하면 더 좋습니다.",
                    Principle =
                        "복잡한 조건식에 이름을 주면(예: bool walking) 그 식이 '무엇을 의미하는지'가 드러납니다. " +
                        "조건을 두 번 쓰지 않아도 되어 중복도 줄고, if 분기의 의도가 명확해집니다."
                }
            }
        },

        new Challenge
        {
            Id = "arch-single-responsibility",
            Mode = ModeInfo.Architecture,
            Theme = "단일 책임 원칙(SRP)",
            Title = "상태·저장·UI를 한 클래스가 다 한다",
            Difficulty = "Medium",
            Summary = "게임 상태, 디스크 저장, HUD 갱신을 모두 떠안은 거대 클래스를 책임별로 분리하세요.",
            Description =
                "Player 클래스가 (1) 체력/점수 상태, (2) PlayerPrefs 저장, (3) GameObject.Find로 UI 갱신까지 전부 담당합니다.\n" +
                "이렇게 책임이 뭉치면 한 가지 이유로 바뀔 때 다른 부분까지 영향을 받고, 재사용·테스트가 어렵습니다.\n\n" +
                "목표: 상태(Player), 저장(Service), 표시(Hud)를 별도 클래스로 분리하세요.",
            BeforeCode = C7Before,
            ReferenceSolution = C7After,
            Rubric =
                "핵심: (1) 저장 로직과 UI 갱신 로직을 Player에서 떼어 전용 클래스로 분리한다. " +
                "(2) 상태 클래스가 GameObject.Find로 UI를 직접 찾지 않는다(강결합/성능 문제). " +
                "(3) 각 클래스가 한 가지 변경 이유만 갖도록 한다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "split-into-classes",
                    Title = "책임을 여러 클래스로 분리",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 50,
                    GoodPatternRegexes = { @"class\s+\w+[\s\S]+\bclass\s+\w+" },
                    GoodFeedback = "✅ 책임을 여러 클래스로 분리했습니다.",
                    MissFeedback = "⚠️ 여전히 하나의 클래스가 모든 책임을 갖고 있습니다. 저장/표시를 별도 클래스로 분리하세요.",
                    Principle =
                        "단일 책임 원칙(SRP)은 '클래스가 바뀌어야 할 이유는 하나여야 한다'는 원칙입니다. 저장 방식이 바뀌어도, UI가 바뀌어도 " +
                        "Player를 건드리지 않게 되면 변경의 파급이 격리되어 유지보수가 쉬워집니다."
                },
                new DetectionRule
                {
                    Id = "no-gameobject-find",
                    Title = "상태 클래스에서 UI 직접 탐색 제거",
                    Kind = RuleKind.RemoveAntiPattern,
                    Weight = 30,
                    AntiPatternRegexes = { @"GameObject\.Find\s*\(" },
                    GoodFeedback = "✅ GameObject.Find로 UI를 직접 찾는 강결합을 제거했습니다.",
                    MissFeedback = "⚠️ 아직 GameObject.Find로 UI를 직접 찾고 있습니다. 느리고 강하게 결합됩니다.",
                    Principle =
                        "GameObject.Find는 씬 전체를 이름으로 탐색해 느리고, 오브젝트 이름이라는 문자열에 강하게 결합됩니다. " +
                        "참조는 인스펙터 주입(SerializeField)이나 전용 표시 클래스로 넘기는 것이 빠르고 견고합니다."
                },
                new DetectionRule
                {
                    Id = "introduce-collaborators",
                    Title = "전용 서비스/표시 클래스 도입",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 20,
                    GoodPatternRegexes = { @"class\s+\w*(Service|Hud|View|Presenter|Repository|Saver|Storage)\w*" },
                    GoodFeedback = "✅ 저장/표시 같은 책임을 이름이 드러나는 전용 클래스로 옮겼습니다.",
                    MissFeedback = "⚠️ 저장/표시를 담당할 전용 클래스(예: PlayerSaveService, PlayerHud)가 보이지 않습니다.",
                    Principle =
                        "역할이 드러나는 협력 클래스(Service/Hud 등)로 분리하면 이름만 봐도 책임 경계가 보입니다. " +
                        "각 클래스는 독립적으로 교체·테스트할 수 있어 시스템이 모듈화됩니다."
                }
            }
        },

        new Challenge
        {
            Id = "arch-polymorphism-over-switch",
            Mode = ModeInfo.Architecture,
            Theme = "타입 분기 → 다형성",
            Title = "enum switch로 타입별 동작 분기",
            Difficulty = "Medium",
            Summary = "enum을 switch로 분기하는 코드를 추상 클래스/다형성으로 바꾸세요.",
            Description =
                "Enemy가 EnemyType enum을 switch로 분기해 데미지를 계산합니다.\n" +
                "적 종류가 늘어날 때마다 이 switch(그리고 비슷한 다른 switch들)를 모두 찾아 수정해야 합니다.\n\n" +
                "목표: 추상 클래스 Enemy와 종류별 하위 클래스(Grunt/Archer/Boss)로 나눠, 동작을 override로 표현하세요.",
            BeforeCode = C8Before,
            ReferenceSolution = C8After,
            Rubric =
                "핵심: (1) type을 검사하는 switch를 제거한다. (2) abstract 메서드와 override로 타입별 동작을 다형적으로 표현한다. " +
                "(3) 종류별 클래스로 분리해 새 적을 추가할 때 기존 코드를 수정하지 않게(OCP) 만든다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "remove-type-switch",
                    Title = "타입 분기 switch 제거",
                    Kind = RuleKind.RemoveAntiPattern,
                    Weight = 40,
                    AntiPatternRegexes = { @"switch\s*\(" },
                    GoodFeedback = "✅ 타입을 검사하는 switch를 제거했습니다.",
                    MissFeedback = "⚠️ 아직 switch로 타입을 분기하고 있습니다. 다형성으로 대체하세요.",
                    Principle =
                        "타입에 따라 동작이 갈리는 switch는 같은 enum을 검사하는 코드 곳곳에 복제되는 경향이 있습니다. " +
                        "다형성은 '어떤 타입인가'의 판단을 런타임 가상 호출에 위임해, 분기 자체를 코드에서 없앱니다."
                },
                new DetectionRule
                {
                    Id = "use-polymorphism",
                    Title = "다형성(abstract / override) 사용",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 35,
                    GoodPatternRegexes = { @"\boverride\b" },
                    GoodFeedback = "✅ abstract/override로 타입별 동작을 다형적으로 표현했습니다.",
                    MissFeedback = "⚠️ override로 타입별 동작을 표현한 코드가 보이지 않습니다.",
                    Principle =
                        "각 하위 타입이 자신의 동작을 override로 정의하면, 호출부는 구체 타입을 몰라도 동일한 메서드를 호출할 수 있습니다(가상 디스패치). " +
                        "동작이 데이터(타입)와 함께 있게 되어 응집도가 올라갑니다."
                },
                new DetectionRule
                {
                    Id = "subclass-per-type",
                    Title = "타입별 클래스 분리",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 25,
                    GoodPatternRegexes = { @"class\s+\w+\s*:\s*Enemy\b" },
                    GoodFeedback = "✅ 적 종류별로 Enemy를 상속한 클래스로 분리했습니다.",
                    MissFeedback = "⚠️ Enemy를 상속하는 종류별 클래스(Grunt/Archer/Boss 등)가 보이지 않습니다.",
                    Principle =
                        "종류별 클래스로 나누면 새 적은 '새 클래스 추가'만으로 끝나고 기존 코드는 건드리지 않습니다(개방-폐쇄 원칙, OCP). " +
                        "확장에는 열려 있고 수정에는 닫힌 구조가 됩니다."
                }
            }
        },

        new Challenge
        {
            Id = "arch-decouple-with-events",
            Mode = ModeInfo.Architecture,
            Theme = "강결합 → 이벤트",
            Title = "다른 시스템을 직접 참조·호출",
            Difficulty = "Hard",
            Summary = "Health가 UI/사운드/매니저를 직접 호출하는 강결합을 C# 이벤트로 끊으세요.",
            Description =
                "Health가 HealthBar, AudioManager를 직접 참조하고 GameManager.Instance까지 직접 호출합니다.\n" +
                "Health는 '체력'만 책임져야 하는데, UI·사운드·게임오버 흐름을 모두 알고 있어 강하게 결합돼 있습니다.\n\n" +
                "목표: Health는 'HealthChanged', 'Died' 같은 이벤트만 발행(invoke)하고, UI/사운드/매니저가 이를 구독하도록 의존성을 뒤집으세요.",
            BeforeCode = C9Before,
            ReferenceSolution = C9After,
            Rubric =
                "핵심: (1) C# event/Action으로 상태 변화를 알린다(?.Invoke). (2) Health가 HealthBar/AudioManager/GameManager를 직접 호출하지 않는다. " +
                "(3) UI/매니저 직접 참조 필드를 제거해 Health가 구독자를 모르게 만든다(의존성 역전).",
            Rules =
            {
                new DetectionRule
                {
                    Id = "raise-events",
                    Title = "이벤트(C# event/Action)로 알림",
                    Kind = RuleKind.AddGoodPattern,
                    Weight = 45,
                    GoodPatternRegexes = { @"\bevent\s+", @"\?\.Invoke\s*\(" },
                    GoodFeedback = "✅ 상태 변화를 이벤트로 발행하도록 바꿨습니다.",
                    MissFeedback = "⚠️ event/Action으로 알리는 코드가 보이지 않습니다. Health는 '알림'만 하고 누가 듣는지는 몰라야 합니다.",
                    Principle =
                        "이벤트는 발행자(Health)와 구독자(UI/사운드)를 느슨하게 연결합니다. 발행자는 누가 듣는지 모른 채 '체력이 변했다'는 사실만 알리고, " +
                        "구독자가 자유롭게 붙고 떨어집니다. 결합 방향이 바뀌어(의존성 역전) 확장이 쉬워집니다."
                },
                new DetectionRule
                {
                    Id = "no-direct-system-calls",
                    Title = "다른 시스템 직접 호출 제거",
                    Kind = RuleKind.RemoveAntiPattern,
                    Weight = 35,
                    AntiPatternRegexes = { @"healthBar\s*\.", @"audioManager\s*\.", @"GameManager\s*\.\s*Instance" },
                    GoodFeedback = "✅ UI/사운드/매니저를 직접 호출하던 코드를 제거했습니다.",
                    MissFeedback = "⚠️ 아직 healthBar/audioManager/GameManager.Instance를 직접 호출하고 있습니다.",
                    Principle =
                        "구체 시스템을 직접 호출하면 Health가 그 시스템 모두에 의존하게 되어, 하나만 바뀌어도 Health를 수정해야 합니다. " +
                        "직접 호출을 이벤트 발행으로 바꾸면 의존이 끊겨 각 시스템을 독립적으로 바꿀 수 있습니다."
                },
                new DetectionRule
                {
                    Id = "remove-direct-refs",
                    Title = "UI/매니저 직접 참조 필드 제거",
                    Kind = RuleKind.RemoveAntiPattern,
                    Weight = 20,
                    AntiPatternRegexes = { @"public\s+HealthBar\b", @"public\s+AudioManager\b" },
                    GoodFeedback = "✅ UI/사운드 시스템에 대한 직접 참조 필드를 제거했습니다.",
                    MissFeedback = "⚠️ HealthBar/AudioManager를 직접 참조하는 필드가 남아 있습니다.",
                    Principle =
                        "직접 참조 필드는 컴파일 타임 의존성을 만듭니다. 참조를 없애고 이벤트로 통신하면, Health는 구독자의 존재 자체를 몰라도 되어 " +
                        "재사용 가능하고 테스트하기 쉬운 독립 모듈이 됩니다."
                }
            }
        },

        // ── 최적화 (추가) ──────────────────────────────────────

        new Challenge
        {
            Id = "opt-compare-tag",
            Mode = ModeInfo.Optimization,
            Theme = "CompareTag",
            Title = "태그 비교에 .tag == 문자열 사용",
            Difficulty = "Easy",
            Summary = "gameObject.tag == \"Enemy\" 대신 CompareTag(\"Enemy\")를 쓰세요.",
            Description =
                "충돌마다 other.gameObject.tag == \"Enemy\" 로 태그를 비교합니다.\n" +
                ".tag 프로퍼티 접근은 내부적으로 새 문자열을 할당(GC)하고, 문자열 비교도 일어납니다.\n\n" +
                "목표: 할당이 없는 CompareTag로 바꾸세요.",
            BeforeCode = C10Before,
            ReferenceSolution = C10After,
            Rubric =
                "핵심: (1) .tag == \"...\" 문자열 비교를 제거한다. (2) CompareTag(\"...\")로 바꾼다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "use-compare-tag", Title = "CompareTag 사용", Kind = RuleKind.AddGoodPattern, Weight = 50,
                    GoodPatternRegexes = { @"CompareTag\s*\(" },
                    GoodFeedback = "✅ CompareTag로 바꿔 문자열 할당 없이 태그를 비교합니다.",
                    MissFeedback = "⚠️ CompareTag 호출이 보이지 않습니다.",
                    Principle =
                        ".tag 프로퍼티는 접근할 때마다 관리 문자열을 새로 만들어 반환(힙 할당)합니다. CompareTag는 내부 태그 ID로 비교해 할당이 전혀 없고, 충돌처럼 잦은 경로에서 GC 부담을 없앱니다."
                },
                new DetectionRule
                {
                    Id = "no-tag-string-eq", Title = ".tag == 문자열 비교 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 50,
                    AntiPatternRegexes = { @"\.tag\s*==" },
                    GoodFeedback = "✅ .tag == 문자열 비교를 제거했습니다.",
                    MissFeedback = "⚠️ 아직 .tag == \"...\" 형태로 비교하고 있습니다.",
                    Principle =
                        "문자열 비교 자체보다 .tag 접근의 할당이 더 큰 문제입니다. CompareTag 한 번으로 할당과 비교를 모두 값싸게 처리합니다."
                }
            }
        },

        new Challenge
        {
            Id = "opt-stringbuilder",
            Mode = ModeInfo.Optimization,
            Theme = "StringBuilder",
            Title = "루프에서 문자열 += 누적",
            Difficulty = "Medium",
            Summary = "루프에서 string +=로 문자열을 쌓는 대신 StringBuilder를 쓰세요.",
            Description =
                "BuildReport는 루프를 돌며 result += ... 로 문자열을 이어 붙입니다.\n" +
                "string은 불변(immutable)이라 += 할 때마다 새 문자열을 통째로 새로 할당합니다.\n\n" +
                "목표: StringBuilder로 버퍼를 재사용해 누적하세요.",
            BeforeCode = C11Before,
            ReferenceSolution = C11After,
            Rubric =
                "핵심: (1) 루프 안의 문자열 += 누적을 없앤다. (2) StringBuilder.Append로 모은 뒤 ToString한다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "use-stringbuilder", Title = "StringBuilder 사용", Kind = RuleKind.AddGoodPattern, Weight = 50,
                    GoodPatternRegexes = { @"new\s+StringBuilder\s*\(" },
                    GoodFeedback = "✅ StringBuilder로 버퍼를 재사용해 누적합니다.",
                    MissFeedback = "⚠️ StringBuilder가 보이지 않습니다.",
                    Principle =
                        "StringBuilder는 내부 가변 버퍼에 문자를 덧붙이고 마지막에 한 번만 문자열을 만듭니다. 중간 문자열 쓰레기가 생기지 않아 루프 길이에 비례한 할당이 사라집니다."
                },
                new DetectionRule
                {
                    Id = "no-string-plus-eq", Title = "문자열 += 누적 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 50,
                    AntiPatternRegexes = { "\\+=\\s*\"", @"result\s*\+=" },
                    GoodFeedback = "✅ 루프 안에서 문자열을 += 로 잇던 코드를 제거했습니다.",
                    MissFeedback = "⚠️ 아직 문자열을 += 로 누적하고 있습니다.",
                    Principle =
                        "string += 는 매번 '기존 + 새 조각'을 담은 새 문자열을 할당합니다. 루프에서 n번 반복하면 대략 O(n^2) 양의 메모리를 복사·할당하게 되어, 길이가 커질수록 급격히 느려집니다."
                }
            }
        },

        // ── 가독성 (추가) ──────────────────────────────────────

        new Challenge
        {
            Id = "read-redundant-boolean",
            Mode = ModeInfo.Readability,
            Theme = "불리언 단순화",
            Title = "if로 true/false를 되돌리기",
            Difficulty = "Easy",
            Summary = "if (조건) return true; else return false; 는 return 조건; 으로 줄이세요.",
            Description =
                "조건이 이미 bool인데도 if/else로 true와 false를 각각 반환하고 있습니다.\n\n" +
                "목표: 조건식을 그대로 반환하세요.",
            BeforeCode = C12Before,
            ReferenceSolution = C12After,
            Rubric =
                "핵심: (1) return true; / return false; 분기를 없앤다. (2) 불리언 식을 그대로 return 한다. 동작은 동일.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "no-return-bool-literals", Title = "return true/false 분기 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 50,
                    AntiPatternRegexes = { @"return\s+true\s*;", @"return\s+false\s*;" },
                    GoodFeedback = "✅ true/false를 직접 반환하던 분기를 없앴습니다.",
                    MissFeedback = "⚠️ 아직 return true; / return false; 로 분기하고 있습니다.",
                    Principle =
                        "조건식의 결과가 이미 bool이므로 if로 다시 true/false를 고를 필요가 없습니다. 분기를 없애면 코드가 절반이 되고 의도가 한 줄로 드러납니다."
                },
                new DetectionRule
                {
                    Id = "return-expression", Title = "불리언 식을 직접 반환", Kind = RuleKind.AddGoodPattern, Weight = 50,
                    GoodPatternRegexes = { @"return\s+[^;]*(&&|\|\||>=|<=|==|!=)[^;]*;" },
                    GoodFeedback = "✅ 조건식을 그대로 반환했습니다.",
                    MissFeedback = "⚠️ 조건식을 그대로 반환하는 형태가 보이지 않습니다.",
                    Principle =
                        "boolean 식 자체가 답이므로 그대로 return하면 됩니다. 중간 단계를 없애 읽는 사람이 '이 함수는 이 조건을 의미한다'를 즉시 이해합니다."
                }
            }
        },

        new Challenge
        {
            Id = "read-name-over-comment",
            Mode = ModeInfo.Readability,
            Theme = "주석 대신 이름",
            Title = "모호한 변수명 + 설명 주석",
            Difficulty = "Medium",
            Summary = "_t, dt 같은 모호한 이름과 설명 주석을, 의도를 담은 이름과 상수로 바꾸세요.",
            Description =
                "Tick은 변수명이 _t, dt이고 매직 넘버 1f가 박혀 있어, 주석으로 동작을 설명해야 합니다.\n\n" +
                "목표: 의도를 담은 이름(_timeSinceLastSpawn, deltaTime)과 상수(SpawnInterval)로 바꿔 주석 없이도 읽히게 하세요.",
            BeforeCode = C13Before,
            ReferenceSolution = C13After,
            Rubric =
                "핵심: (1) _t, dt 같은 모호한 이름을 의도가 드러나는 이름으로 바꾼다. (2) 매직 넘버 1f를 const로 추출한다. " +
                "(3) 파라미터 dt를 deltaTime처럼 명확히 바꾼다. 그러면 설명 주석이 불필요해진다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "no-cryptic-names", Title = "모호한 이름(_t, dt) 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 40,
                    AntiPatternRegexes = { @"\b_t\b", @"\bdt\b" },
                    GoodFeedback = "✅ _t, dt 같은 모호한 이름을 없앴습니다.",
                    MissFeedback = "⚠️ 아직 _t, dt 같은 모호한 이름이 남아 있습니다.",
                    Principle =
                        "이름이 부족하면 주석으로 설명하게 됩니다. 이름에 의도를 담으면 코드 자체가 문서가 되고, 주석과 코드가 어긋날 위험도 사라집니다."
                },
                new DetectionRule
                {
                    Id = "extract-interval-const", Title = "매직 넘버를 상수로", Kind = RuleKind.AddGoodPattern, Weight = 30,
                    GoodPatternRegexes = { @"const\s+float\s+\w+\s*=" },
                    GoodFeedback = "✅ 주기 값을 이름 있는 const로 추출했습니다.",
                    MissFeedback = "⚠️ 1f가 무엇인지 설명하는 const가 보이지 않습니다.",
                    Principle =
                        "1f처럼 박힌 숫자는 '무엇'인지 숨깁니다. SpawnInterval 같은 상수로 만들면 의미가 드러나고 값 변경 지점도 한 곳으로 모입니다."
                },
                new DetectionRule
                {
                    Id = "descriptive-param", Title = "서술적 파라미터명", Kind = RuleKind.AddGoodPattern, Weight = 30,
                    GoodPatternRegexes = { @"\bdeltaTime\b" },
                    GoodFeedback = "✅ 파라미터를 deltaTime처럼 명확하게 바꿨습니다.",
                    MissFeedback = "⚠️ dt 같은 약어 대신 deltaTime처럼 또렷한 이름을 쓰면 더 좋습니다.",
                    Principle =
                        "약어는 작성자만 압니다. deltaTime처럼 풀어 쓰면 읽는 사람이 추측하지 않아도 되어 이해 속도가 빨라집니다."
                }
            }
        },

        // ── 구조 (추가) ────────────────────────────────────────

        new Challenge
        {
            Id = "arch-inject-over-find",
            Mode = ModeInfo.Architecture,
            Theme = "의존성 주입",
            Title = "FindObjectOfType로 참조 획득",
            Difficulty = "Medium",
            Summary = "FindObjectOfType로 씬을 뒤지는 대신 [SerializeField]로 주입하세요.",
            Description =
                "Turret이 Start에서 FindObjectOfType<GameManager>()로 매니저를 찾습니다.\n" +
                "씬 전체를 스캔해 느리고, 의존성이 코드 속에 숨어 인스펙터에서 보이지 않습니다.\n\n" +
                "목표: [SerializeField]로 의존성을 명시적으로 주입하세요.",
            BeforeCode = C14Before,
            ReferenceSolution = C14After,
            Rubric =
                "핵심: (1) FindObjectOfType 호출을 제거한다. (2) [SerializeField]로 참조를 인스펙터에서 주입한다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "no-findobjectoftype", Title = "FindObjectOfType 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 50,
                    AntiPatternRegexes = { @"FindObjectOfType\s*<" },
                    GoodFeedback = "✅ FindObjectOfType로 씬을 스캔하던 코드를 제거했습니다.",
                    MissFeedback = "⚠️ 아직 FindObjectOfType로 참조를 찾고 있습니다.",
                    Principle =
                        "FindObjectOfType는 씬의 모든 오브젝트를 훑어 타입을 찾습니다(느림). 게다가 의존성이 코드 안에 숨어, 무엇에 의존하는지 외부에서 알 수 없습니다."
                },
                new DetectionRule
                {
                    Id = "use-serializefield", Title = "[SerializeField] 주입", Kind = RuleKind.AddGoodPattern, Weight = 50,
                    GoodPatternRegexes = { @"\[SerializeField\]" },
                    GoodFeedback = "✅ [SerializeField]로 의존성을 명시적으로 주입했습니다.",
                    MissFeedback = "⚠️ [SerializeField]로 참조를 주입하는 코드가 보이지 않습니다.",
                    Principle =
                        "[SerializeField]는 의존성을 인스펙터에 드러내 주입하게 합니다. 런타임 탐색이 사라져 빠르고, 무엇이 필요한지 한눈에 보이며, 다른 구현으로 교체하기도 쉽습니다."
                }
            }
        },

        new Challenge
        {
            Id = "arch-depend-on-interface",
            Mode = ModeInfo.Architecture,
            Theme = "인터페이스 의존",
            Title = "구체 클래스를 직접 new",
            Difficulty = "Hard",
            Summary = "Notifier가 EmailSender를 직접 new 하는 대신 인터페이스에 의존하고 주입받게 하세요.",
            Description =
                "Notifier가 EmailSender를 직접 생성해 사용합니다. 알림 수단을 슬랙/푸시로 바꾸려면 Notifier를 수정해야 하고,\n" +
                "테스트에서 진짜 메일을 보내게 됩니다.\n\n" +
                "목표: IMessageSender 인터페이스를 만들고, Notifier는 그 인터페이스에 의존하며 구현을 생성자로 주입받게 하세요.",
            BeforeCode = C15Before,
            ReferenceSolution = C15After,
            Rubric =
                "핵심: (1) 전송 추상화를 위한 인터페이스(I...)를 도입한다. (2) 구체 클래스를 직접 new 하지 않는다. " +
                "(3) 구현을 생성자/인터페이스로 주입한다(DIP).",
            Rules =
            {
                new DetectionRule
                {
                    Id = "introduce-interface", Title = "인터페이스 도입", Kind = RuleKind.AddGoodPattern, Weight = 40,
                    GoodPatternRegexes = { @"interface\s+I\w+" },
                    GoodFeedback = "✅ 전송을 추상화하는 인터페이스를 도입했습니다.",
                    MissFeedback = "⚠️ 추상화할 인터페이스(예: IMessageSender)가 보이지 않습니다.",
                    Principle =
                        "인터페이스는 '무엇을 하는가'만 정의하고 '어떻게'는 구현에 맡깁니다. 호출부가 인터페이스에 의존하면 구현을 자유롭게 갈아끼울 수 있습니다."
                },
                new DetectionRule
                {
                    Id = "no-concrete-new", Title = "구체 타입 직접 new 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 30,
                    AntiPatternRegexes = { @"new\s+EmailSender\s*\(" },
                    GoodFeedback = "✅ 구체 클래스를 직접 생성하던 코드를 제거했습니다.",
                    MissFeedback = "⚠️ 아직 new EmailSender()로 구체 타입에 직접 의존합니다.",
                    Principle =
                        "직접 new 하면 그 구체 타입에 못박힙니다. 생성 책임을 밖으로 빼고 주입받으면 의존성이 역전(DIP)되어 결합이 끊깁니다."
                },
                new DetectionRule
                {
                    Id = "constructor-injection", Title = "의존성 주입(생성자)", Kind = RuleKind.AddGoodPattern, Weight = 30,
                    GoodPatternRegexes = { @"public\s+Notifier\s*\(" },
                    GoodFeedback = "✅ 구현을 생성자로 주입받도록 만들었습니다.",
                    MissFeedback = "⚠️ 구현을 주입받는 생성자가 보이지 않습니다.",
                    Principle =
                        "생성자 주입은 객체가 필요로 하는 협력자를 외부에서 받게 합니다. 테스트에서는 가짜(mock) 구현을 넣을 수 있어 단위 테스트가 쉬워집니다."
                }
            }
        },

        // ── 안전성 / 버그 ──────────────────────────────────────

        new Challenge
        {
            Id = "safe-null-guard",
            Mode = ModeInfo.Safety,
            Theme = "null 검사",
            Title = "null일 수 있는 인자를 바로 사용",
            Difficulty = "Easy",
            Summary = "인자가 null일 수 있는데 바로 멤버에 접근합니다. null 가드를 추가하세요.",
            Description =
                "Open(key)는 key가 null일 수 있는데 곧바로 key.name에 접근해 NullReferenceException 위험이 있습니다.\n\n" +
                "목표: 진입부에서 null을 걸러내는 가드를 추가하세요.",
            BeforeCode = C16Before,
            ReferenceSolution = C16After,
            Rubric =
                "핵심: (1) 멤버 접근 전에 null 검사를 한다(== null 가드 또는 ?. 사용). (2) null이면 조기 반환 등으로 안전하게 빠져나간다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "add-null-check", Title = "null 검사 추가", Kind = RuleKind.AddGoodPattern, Weight = 60,
                    GoodPatternRegexes = { @"==\s*null", @"!=\s*null", @"\?\." },
                    GoodFeedback = "✅ 멤버 접근 전에 null을 검사합니다.",
                    MissFeedback = "⚠️ null 검사가 보이지 않습니다. key가 null이면 바로 크래시합니다.",
                    Principle =
                        "null인 참조의 멤버에 접근하면 NullReferenceException이 납니다. 경계(진입부)에서 null을 검사하면 크래시를 막고, 이 함수가 무엇을 전제하는지가 명확해집니다."
                },
                new DetectionRule
                {
                    Id = "guard-return", Title = "조기 반환으로 보호", Kind = RuleKind.AddGoodPattern, Weight = 40,
                    GoodPatternRegexes = { @"\)\s*return\s*;" },
                    GoodFeedback = "✅ null이면 조기 반환해 이후 로직을 보호합니다.",
                    MissFeedback = "⚠️ null일 때 안전하게 빠져나가는 처리(가드)가 보이지 않습니다.",
                    Principle =
                        "유효하지 않은 입력을 앞에서 return으로 차단하면 본문은 '유효한 경우'만 다룹니다. 방어 코드가 한 곳에 모여 흐름이 단순해집니다."
                }
            }
        },

        new Challenge
        {
            Id = "safe-divide-zero",
            Mode = ModeInfo.Safety,
            Theme = "0 나눗셈 / 정수 나눗셈",
            Title = "0 검사 없이 나눗셈, 그리고 정수 나눗셈",
            Difficulty = "Easy",
            Summary = "count가 0이면 예외, int/int는 소수점이 잘립니다. 둘 다 고치세요.",
            Description =
                "Average는 total / count를 그대로 반환합니다. count가 0이면 DivideByZeroException이 나고,\n" +
                "int / int 라서 결과의 소수점이 잘려 평균이 부정확합니다.\n\n" +
                "목표: 0 가드와 float 캐스팅을 추가하세요.",
            BeforeCode = C17Before,
            ReferenceSolution = C17After,
            Rubric =
                "핵심: (1) count == 0(또는 <= 0) 가드를 둔다. (2) 정수 나눗셈 대신 (float) 캐스팅으로 실수 나눗셈을 한다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "guard-zero", Title = "0 나눗셈 가드", Kind = RuleKind.AddGoodPattern, Weight = 60,
                    GoodPatternRegexes = { @"count\s*==\s*0", @"count\s*<=\s*0" },
                    GoodFeedback = "✅ 분모가 0인 경우를 먼저 막았습니다.",
                    MissFeedback = "⚠️ count가 0일 때를 막는 가드가 보이지 않습니다.",
                    Principle =
                        "정수 나눗셈에서 0으로 나누면 DivideByZeroException이 발생해 게임이 멈출 수 있습니다. 분모가 0인 경계를 먼저 처리하는 것이 안전한 코드의 기본입니다."
                },
                new DetectionRule
                {
                    Id = "float-cast", Title = "실수 나눗셈(float 캐스팅)", Kind = RuleKind.AddGoodPattern, Weight = 40,
                    GoodPatternRegexes = { @"\(float\)" },
                    GoodFeedback = "✅ (float) 캐스팅으로 소수점이 잘리지 않게 했습니다.",
                    MissFeedback = "⚠️ int / int 정수 나눗셈이 그대로라 평균의 소수점이 잘립니다.",
                    Principle =
                        "int / int는 결과도 int라 5/2가 2가 됩니다(소수점 버림). 한쪽을 float로 캐스팅하면 실수 나눗셈이 되어 정확한 평균을 얻습니다."
                }
            }
        },

        new Challenge
        {
            Id = "safe-modify-during-iteration",
            Mode = ModeInfo.Safety,
            Theme = "순회 중 수정",
            Title = "foreach 중에 같은 리스트를 Remove",
            Difficulty = "Medium",
            Summary = "foreach로 도는 도중 컬렉션을 수정하면 예외가 납니다. 안전하게 제거하세요.",
            Description =
                "RemoveExpired는 items를 foreach로 돌면서 같은 items에서 Remove를 호출합니다.\n" +
                "순회 중 컬렉션을 수정하면 열거자가 깨져 InvalidOperationException이 발생합니다.\n\n" +
                "목표: 뒤에서 앞으로 인덱스 루프를 돌며 RemoveAt 하거나, 복사본을 순회하는 식으로 안전하게 제거하세요.",
            BeforeCode = C18Before,
            ReferenceSolution = C18After,
            Rubric =
                "핵심: (1) foreach 순회 중 같은 컬렉션을 Remove하는 코드를 없앤다. (2) 역방향 인덱스 루프 + RemoveAt, 또는 RemoveAll/복사본 순회로 안전하게 제거한다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "no-remove-in-foreach", Title = "순회 중 Remove 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 50,
                    AntiPatternRegexes = { @"items\.Remove\s*\(" },
                    GoodFeedback = "✅ 순회 중 같은 리스트를 Remove하던 코드를 없앴습니다.",
                    MissFeedback = "⚠️ 아직 items.Remove(...)로 순회 중 컬렉션을 수정하고 있습니다.",
                    Principle =
                        "foreach는 내부 열거자(enumerator)로 도는데, 도중에 원소를 추가/삭제하면 열거자 상태가 깨져 InvalidOperationException이 납니다."
                },
                new DetectionRule
                {
                    Id = "safe-removal", Title = "안전한 제거 방식", Kind = RuleKind.AddGoodPattern, Weight = 50,
                    GoodPatternRegexes = { @"RemoveAt\s*\(", @"RemoveAll\s*\(", @"for\s*\([^;]*Count\s*-\s*1" },
                    GoodFeedback = "✅ 역방향 인덱스 루프/RemoveAt(또는 RemoveAll)로 안전하게 제거합니다.",
                    MissFeedback = "⚠️ 안전한 제거 방식(역방향 인덱스 + RemoveAt 등)이 보이지 않습니다.",
                    Principle =
                        "뒤에서 앞으로 인덱스를 줄이며 RemoveAt하면, 지운 뒤에도 아직 보지 않은 앞쪽 인덱스가 밀리지 않아 안전합니다. List.RemoveAll(predicate)이나 복사본 순회도 좋은 대안입니다."
                }
            }
        },

        new Challenge
        {
            Id = "safe-float-equality",
            Mode = ModeInfo.Safety,
            Theme = "부동소수점 비교",
            Title = "float를 == 로 정확히 비교",
            Difficulty = "Easy",
            Summary = "float 값을 ==로 비교하면 오차 때문에 거의 맞지 않습니다. 근사 비교를 쓰세요.",
            Description =
                "Arrived()는 위치 x를 target과 == 로 정확히 비교합니다.\n" +
                "float는 누적 오차가 있어 정확히 같아지는 경우가 드물어 ==는 거의 false가 됩니다.\n\n" +
                "목표: Mathf.Approximately(또는 허용 오차 비교)로 바꾸세요.",
            BeforeCode = C19Before,
            ReferenceSolution = C19After,
            Rubric =
                "핵심: (1) float == 정확 비교를 없앤다. (2) Mathf.Approximately(또는 Mathf.Abs(a-b) < epsilon)로 '충분히 가까운가'를 판단한다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "use-approximately", Title = "근사 비교 사용", Kind = RuleKind.AddGoodPattern, Weight = 50,
                    GoodPatternRegexes = { @"Mathf\.Approximately\s*\(", @"Mathf\.Abs\s*\(" },
                    GoodFeedback = "✅ 근사 비교(Mathf.Approximately/Abs)로 바꿨습니다.",
                    MissFeedback = "⚠️ 근사 비교가 보이지 않습니다.",
                    Principle =
                        "float는 이진 부동소수점이라 0.1 같은 값도 정확히 표현되지 않고 연산마다 오차가 쌓입니다. '충분히 가까우면 같다'고 보는 근사 비교가 올바른 접근입니다."
                },
                new DetectionRule
                {
                    Id = "no-float-eq", Title = "float == 정확 비교 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 50,
                    AntiPatternRegexes = { @"==\s*target" },
                    GoodFeedback = "✅ float를 ==로 정확히 비교하던 코드를 제거했습니다.",
                    MissFeedback = "⚠️ 아직 float를 == target 으로 정확히 비교하고 있습니다.",
                    Principle =
                        "==는 비트가 완전히 같아야 참입니다. 부동소수점에서는 그 조건이 거의 성립하지 않아, 도착 판정 같은 로직이 영영 참이 되지 않는 버그로 이어집니다."
                }
            }
        },

        // ── 자료구조 / 메모리 ──────────────────────────────────

        new Challenge
        {
            Id = "ds-contains-to-hashset",
            Mode = ModeInfo.DataStructure,
            Theme = "List.Contains → HashSet",
            Title = "루프 안에서 List.Contains로 중복 검사",
            Difficulty = "Medium",
            Summary = "루프마다 List.Contains(O(n))로 검사하면 전체 O(n^2). HashSet으로 바꾸세요.",
            Description =
                "Unique는 본 적 있는지 seen.Contains(x)로 매번 확인합니다. List.Contains는 선형 탐색이라,\n" +
                "입력 길이 n에 대해 전체가 O(n^2)이 됩니다.\n\n" +
                "목표: 멤버십 검사를 HashSet으로 바꿔 평균 O(1)로 만드세요.",
            BeforeCode = C20Before,
            ReferenceSolution = C20After,
            Rubric =
                "핵심: (1) 반복되는 List.Contains 멤버십 검사를 없앤다. (2) HashSet으로 중복/포함 검사를 평균 O(1)로 한다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "use-hashset", Title = "HashSet 사용", Kind = RuleKind.AddGoodPattern, Weight = 50,
                    GoodPatternRegexes = { @"HashSet<" },
                    GoodFeedback = "✅ 멤버십 검사를 HashSet으로 바꿨습니다.",
                    MissFeedback = "⚠️ HashSet이 보이지 않습니다.",
                    Principle =
                        "HashSet은 해시로 원소를 분산 저장해 포함 여부를 평균 O(1)에 판단합니다. HashSet.Add는 새로 추가됐는지 bool로 알려줘 중복 검사까지 한 번에 처리합니다."
                },
                new DetectionRule
                {
                    Id = "no-list-contains", Title = "List.Contains 반복 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 50,
                    AntiPatternRegexes = { @"\.Contains\s*\(" },
                    GoodFeedback = "✅ 루프 안에서 List.Contains로 선형 탐색하던 코드를 없앴습니다.",
                    MissFeedback = "⚠️ 아직 .Contains로 선형 탐색을 반복하고 있습니다.",
                    Principle =
                        "List.Contains는 처음부터 끝까지 훑는 O(n) 연산입니다. 루프 안에서 매번 부르면 O(n^2)이 되어, 원소가 많아질수록 급격히 느려집니다."
                }
            }
        },

        new Challenge
        {
            Id = "ds-linear-search-to-dictionary",
            Mode = ModeInfo.DataStructure,
            Theme = "선형 탐색 → Dictionary",
            Title = "리스트를 id로 선형 탐색",
            Difficulty = "Medium",
            Summary = "id로 찾을 때마다 리스트를 처음부터 훑습니다. Dictionary로 O(1) 조회하세요.",
            Description =
                "EnemyDb.Find는 _enemies 리스트를 foreach로 돌며 id가 맞는 항목을 찾습니다.\n" +
                "조회가 잦으면 매번 O(n) 탐색이라 비효율적입니다.\n\n" +
                "목표: Dictionary<int, Enemy>로 두어 id 조회를 평균 O(1)로 만드세요.",
            BeforeCode = C21Before,
            ReferenceSolution = C21After,
            Rubric =
                "핵심: (1) Dictionary<id, Enemy>로 보관해 조회를 O(1)로 한다. (2) TryGetValue로 없을 때도 예외 없이 처리한다. (3) 선형 탐색 루프를 없앤다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "use-dictionary", Title = "Dictionary로 조회", Kind = RuleKind.AddGoodPattern, Weight = 50,
                    GoodPatternRegexes = { @"Dictionary<" },
                    GoodFeedback = "✅ id로 빠르게 찾도록 Dictionary로 바꿨습니다.",
                    MissFeedback = "⚠️ Dictionary가 보이지 않습니다.",
                    Principle =
                        "Dictionary는 키(id)를 해시해 값을 평균 O(1)에 찾습니다. 조회가 잦은 데이터는 리스트보다 키 기반 자료구조가 훨씬 효율적입니다."
                },
                new DetectionRule
                {
                    Id = "use-trygetvalue", Title = "TryGetValue 사용", Kind = RuleKind.AddGoodPattern, Weight = 30,
                    GoodPatternRegexes = { @"TryGetValue\s*\(" },
                    GoodFeedback = "✅ TryGetValue로 없을 때도 안전하게 처리합니다.",
                    MissFeedback = "⚠️ TryGetValue로 안전 조회하면 더 좋습니다.",
                    Principle =
                        "TryGetValue는 키가 없으면 예외 대신 false를 돌려주고 out으로 값을 줍니다. 존재 검사와 조회를 한 번에 처리해 중복 탐색을 피합니다."
                },
                new DetectionRule
                {
                    Id = "no-linear-scan", Title = "선형 탐색 루프 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 20,
                    AntiPatternRegexes = { @"foreach\s*\([^)]*\b_enemies\b" },
                    GoodFeedback = "✅ 리스트를 처음부터 훑던 선형 탐색을 없앴습니다.",
                    MissFeedback = "⚠️ 아직 foreach로 _enemies를 선형 탐색하고 있습니다.",
                    Principle =
                        "키 기반 자료구조를 쓰면 '전부 훑는' 루프 자체가 필요 없어집니다. 탐색 비용이 O(n)에서 O(1)로 떨어집니다."
                }
            }
        },

        new Challenge
        {
            Id = "ds-avoid-boxing",
            Mode = ModeInfo.DataStructure,
            Theme = "박싱 제거",
            Title = "비제네릭 ArrayList로 int 저장",
            Difficulty = "Medium",
            Summary = "ArrayList에 int를 넣으면 박싱·언박싱이 일어납니다. 제네릭 컬렉션으로 바꾸세요.",
            Description =
                "IntStack은 ArrayList에 int를 담습니다. ArrayList는 object로 저장하므로 넣을 때마다 박싱(힙 할당),\n" +
                "꺼낼 때마다 (int) 언박싱 캐스트가 필요합니다.\n\n" +
                "목표: Stack<int> 같은 제네릭 컬렉션으로 바꿔 박싱과 캐스트를 없애세요.",
            BeforeCode = C22Before,
            ReferenceSolution = C22After,
            Rubric =
                "핵심: (1) 비제네릭 ArrayList를 없앤다. (2) 제네릭 컬렉션(Stack<int>/List<int> 등)으로 값 타입을 그대로 담는다. (3) (int) 언박싱 캐스트를 없앤다.",
            Rules =
            {
                new DetectionRule
                {
                    Id = "no-arraylist", Title = "비제네릭 ArrayList 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 50,
                    AntiPatternRegexes = { @"\bArrayList\b" },
                    GoodFeedback = "✅ 박싱을 유발하는 ArrayList를 없앴습니다.",
                    MissFeedback = "⚠️ 아직 ArrayList(비제네릭)를 사용 중입니다.",
                    Principle =
                        "ArrayList는 원소를 object로 저장합니다. int 같은 값 타입을 넣으면 힙에 박스를 만들어 담고(박싱), 꺼낼 때 캐스트로 풀어야 해(언박싱) 할당과 비용이 늘고 타입 안전성도 잃습니다."
                },
                new DetectionRule
                {
                    Id = "use-generic", Title = "제네릭 컬렉션 사용", Kind = RuleKind.AddGoodPattern, Weight = 30,
                    GoodPatternRegexes = { @"(Stack|List|Queue)<int>" },
                    GoodFeedback = "✅ 제네릭 컬렉션으로 값 타입을 그대로 담습니다.",
                    MissFeedback = "⚠️ Stack<int> 같은 제네릭 컬렉션이 보이지 않습니다.",
                    Principle =
                        "제네릭 컬렉션은 int를 박싱 없이 그대로 저장합니다. 할당이 사라지고, 컴파일 타임에 타입이 보장되어 캐스트도 필요 없습니다."
                },
                new DetectionRule
                {
                    Id = "no-unbox-cast", Title = "언박싱 캐스트 제거", Kind = RuleKind.RemoveAntiPattern, Weight = 20,
                    AntiPatternRegexes = { @"\(int\)\s*_items" },
                    GoodFeedback = "✅ (int) 언박싱 캐스트를 없앴습니다.",
                    MissFeedback = "⚠️ 아직 (int)_items[...] 언박싱 캐스트가 남아 있습니다.",
                    Principle =
                        "object에서 값 타입을 꺼낼 때의 (int) 캐스트가 언박싱입니다. 제네릭을 쓰면 애초에 박스가 없으니 이 캐스트도 사라집니다."
                }
            }
        }
    };
}
