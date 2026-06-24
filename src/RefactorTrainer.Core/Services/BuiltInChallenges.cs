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

    public static IReadOnlyList<Challenge> All { get; } = BuildAll();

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
        }
    };
}
