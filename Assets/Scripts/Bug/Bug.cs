using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class Bug : MonoBehaviour, IBug
{
    protected Grid grid;
    protected EconomyManager economyManager;

    protected int gold = BugRules.BaseGold;

    protected virtual BugMove Move => BugMove.Chase;
    /// <summary>식물에 닿으면 멈춰서 먹는가.</summary>
    protected virtual bool StopsToEat => true;
    /// <summary>식물 하나를 먹느라 멈춰 있는 시간(초).</summary>
    protected virtual float EatingSeconds => BugRules.EatingSeconds;
    protected BugMotion Motion { get; private set; }
    protected IBugTargets Targets => grid;

    [SerializeField]
    protected float speed;
    [SerializeField]
    protected float hitRange;
    protected bool isDie = false;
    protected bool isHit = false;
    /// <summary>잡혔거나 사라지는 중인가. 이때부터는 경고가 가리키지 않는다.</summary>
    public bool IsDying => isDie;

    // 씬에 있는 벌레 전부 (무당벌레 포함). 마우스 경고와 밤의 잠들기가 여기서 찾는다.
    private static readonly List<Bug> s_all = new List<Bug>();
    public static IReadOnlyList<Bug> All => s_all;

    /// <summary>
    /// 잠든 벌레인가. 밤이 되면 낮에 남아 있던 벌레가 잠들고, 낮을 스킵해 나오지 못한 벌레도 잠든 채로 나타난다.
    /// 움직이거나 먹지 않고, 잡으면 보상을 주며, 아침이 되면 보상 없이 사라진다.
    /// </summary>
    public bool IsAsleep { get; private set; }
    /// <summary>밤에 잠드는 벌레인가. 무당벌레는 잠들지 않는다.</summary>
    protected virtual bool SleepsAtNight => true;

    // 경고가 뜨는 범위. 벌레가 들어올 화면 가장자리의 안쪽이고, 모서리에서도 화면 밖으로 잘리지 않는다.
    private const float WarningMaxX = 8f, WarningMaxY = 4f;

    private float rotationOffset = -90f;

    private static GameObject s_bugKillerPrefab;
    private static GameObject s_warningPrefab;
    private static GameObject s_sleepEffectPrefab;
    private static EconomyManager s_economyManager;
    private static Grid s_grid;
    private static Camera s_mainCamera;

    private GameObject bugKiller;
    private GameObject WarningSign;
    private GameObject sleepEffect;

    // 잠든 표시가 나오는 머리의 자리. 벌레 기준이고, 벌레 스프라이트는 위쪽이 머리다.
    private static readonly Vector3 SleepEffectHead = new Vector3(0f, 0.7f, 0f);

    protected Coroutine movingCoroutine;

    //각종 효과 관련
    [SerializeField] private float dissolveDuration = 1.0f; // 분해 애니메이션 지속 시간
    private SpriteRenderer[] childSpriteRenderers;
    private Material[] childMaterials;
    [SerializeField] private GameObject vanishEffect;
    private RoachSpineView roach;



    protected virtual void OnEnable() => s_all.Add(this);
    protected virtual void OnDisable() => s_all.Remove(this);

    protected virtual void Start()
    {
        if (s_bugKillerPrefab == null) s_bugKillerPrefab = Resources.Load<GameObject>(ResourcePaths.BugKillerPrefab);
        if (s_warningPrefab == null) s_warningPrefab = Resources.Load<GameObject>(ResourcePaths.WarningPrefab);
        if (s_sleepEffectPrefab == null) s_sleepEffectPrefab = Resources.Load<GameObject>(ResourcePaths.BugSleepEffectPrefab);
        if (s_economyManager == null) s_economyManager = FindAnyObjectByType<EconomyManager>();
        if (s_grid == null) s_grid = FindAnyObjectByType<Grid>();
        if (s_mainCamera == null) s_mainCamera = Camera.main;

        economyManager = s_economyManager;
        grid = s_grid;

        childSpriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        childMaterials = new Material[childSpriteRenderers.Length];
        for (int i = 0; i < childSpriteRenderers.Length; i++)
        {
            childMaterials[i] = childSpriteRenderers[i].material;
        }
        roach = RoachSpineView.TryCreate(transform);

        float mul = ModManager.Instance
        ? ModManager.Instance.GetMul(StatId.BugSpeedMul, -1)
        : 1f;
        speed = BugRules.GetSpeed(speed, grid.Modifiers, mul);
        Motion = new BugMotion(Move, speed, StopsToEat) { Position = transform.position };

        InitBug();
    }

    private void LateUpdate()
    {
        if (!isDie && roach != null)
            roach.Tick(Time.deltaTime, Motion.IsEating, IsAsleep || isHit);
    }

    /// <summary>소환한 직후(Start 전)에 부른다. 경고 없이 낮에 벌레가 나타나는 자리에 잠든 채로 나타난다.</summary>
    public void SpawnAsleep() => IsAsleep = true;

    /// <summary>밤이 되어 있던 자리에서 그대로 잠든다.</summary>
    /// <returns>잠들었으면 true. 이미 잠들었거나 죽는 중이거나 잠들지 않는 벌레면 false.</returns>
    public bool FallAsleep()
    {
        if (IsAsleep || isDie || !SleepsAtNight) return false;

        IsAsleep = true;
        HideWarningSign();
        Motion.Position = transform.position; // 지금 있는 자리에 머문다
        ShowAsleep();
        return true;
    }

    protected virtual void InitBug()
    {
        // 잠든 채로 나타나는 벌레도 낮에 벌레가 나타나는 자리에 놓인다
        Motion.PlaceAtRandomEdge();
        transform.position = Motion.Position;

        if (IsAsleep)
        {
            transform.rotation = Quaternion.Euler(0f, 0f, GameRun.Rng.Bug.Range(0f, 360f)); // 제각각 다른 쪽을 보고 눕는다
            ShowAsleep();
            return;
        }

        StartCoroutine(Warning());
    }

    // 잠든 모습. 잠든 스프라이트가 준비되면 여기서 바꾼다. 지금은 애니메이션을 멈추고 머리 위에 잠든 표시를 띄운다.
    // 잠든 표시는 프리팹(ResourcePaths.BugSleepEffectPrefab)째로 바꿀 수 있다. 벌레가 어느 쪽으로 누워도 표시는 똑바로 선다.
    private void ShowAsleep()
    {
        foreach (Animator animator in GetComponentsInChildren<Animator>(true)) animator.speed = 0f;

        if (sleepEffect == null && s_sleepEffectPrefab != null)
            sleepEffect = Instantiate(s_sleepEffectPrefab, transform.TransformPoint(SleepEffectHead), Quaternion.identity);
    }

    // 잡히거나 사라지기 시작하면 잠든 표시도 바로 끝낸다
    private void HideSleepEffect()
    {
        if (sleepEffect != null) Destroy(sleepEffect);
    }

    protected virtual void Update()
    {
        if (Input.GetMouseButtonDown(0) && ClickRouter.Instance.CanPressFarm && grid.IsFarmTime)
        {
            if (s_mainCamera == null) s_mainCamera = Camera.main;
            Vector3 mousePos = s_mainCamera.ScreenToWorldPoint(new Vector3 (Input.mousePosition.x, Input.mousePosition.y, 0));
            //Debug.Log(mousePos);
            if (Mathf.Abs(transform.position.x - mousePos.x) < hitRange && Mathf.Abs(transform.position.y - mousePos.y) < hitRange)
            { 
                StartCoroutine(HitBug());
            }
        }
    }

    protected virtual IEnumerator Warning()
    {
        ShowWarningSign();
        yield return new WaitForSeconds(BugRules.WarningSeconds);
        DestroyWarningSign(2.0f);
        movingCoroutine = StartCoroutine(Moving());
    }

    /// <summary>스스로 움직일 수 있는가. 아니면 그 자리에 머문다.</summary>
    protected virtual bool CanMove => grid.Breeder.GetIsBreeding() && !isDie && !isHit;

    protected virtual IEnumerator Moving()
    {
        Motion.Position = transform.position; // 무당벌레는 벌레를 쫓다가 다른 자리에서 다시 시작한다
        Motion.Begin();
        yield return null;

        // 잠든 동안에는 그 자리에 머문다
        while (IsAsleep || Motion.Step(Time.deltaTime, CanMove, Targets))
        {
            ApplyMotion();
            yield return null;
        }
        Destroy(gameObject);
    }

    /// <summary>움직인 자리로 옮기고 진행 방향을 본다.</summary>
    protected void ApplyMotion()
    {
        Vector2 delta = Motion.Position - (Vector2)transform.position;
        if (delta == Vector2.zero) return;
        Face(delta);
        transform.position = new Vector3(Motion.Position.x, Motion.Position.y, transform.position.z);
    }

    private void Face(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + rotationOffset);
    }

    /// <summary>네펜데스의 페로몬에 이끌린다.</summary>
    public void LureTo(Nepenthes nepenthes) => Motion?.LureTo(nepenthes.gridIndex);

    private void ShowWarningSign()
    {
        WarningSign = Instantiate(s_warningPrefab);
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, -WarningMaxX, WarningMaxX);
        pos.y = Mathf.Clamp(pos.y, -WarningMaxY, WarningMaxY);
        WarningSign.transform.position = pos;
    }

    protected void DestroyWarningSign(float delay)
    {
        Destroy(WarningSign, delay);
    }

    // 벌레가 잡히거나 사라지면 경고도 바로 끝낸다
    private void HideWarningSign()
    {
        if (WarningSign != null) Destroy(WarningSign);
    }

    protected virtual void OnDestroy()
    {
        roach?.Release();
        HideWarningSign();
        HideSleepEffect();
    }


    protected virtual void OnTriggerEnter(Collider obj)
    {
        Plant plant = obj.gameObject.GetComponent<Plant>();
        if (plant != null && !isDie && !IsAsleep)
        {
            touched = plant;
            if (plant is Nepenthes) plant.PlaySpineAction();
            BugRules.Touch(this, plant.State);
        }
    }

    // ───── IBug ─────

    private Plant touched;

    GridModifiers IBug.Modifiers => grid.Modifiers;
    void IBug.AddGold(int amount) => economyManager.AddGold(amount);
    void IBug.AddPestResistance(float value) => grid.Upgrades.AddAdditionalPestResistance(value);
    bool IBug.EatPlant(PlantState plant) => touched.Die(DeathCause.Bug, this);
    void IBug.OnPlantEaten() => GameEvents.RaisePeaDiedByBug();
    void IBug.StartEating() => Motion.Eat(EatingSeconds);
    void IBug.Die() => StartCoroutine(KillBug());

    void IBug.OnKilled()
    {
        GameEvents.RaiseBugKilled();
        if (GameManager.Instance?.Tutorial == null)
            CodexProgress.AddBugKill(GetType().Name);
    }

    protected void MoveToward(Vector2 targetPos, float s)
    {
        Vector2 current = transform.position;
        if (targetPos != current) Face(targetPos - current);
        Vector2 next = Vector2.MoveTowards(current, targetPos, s * Time.deltaTime);
        transform.position = new Vector3(next.x, next.y, transform.position.z);
    }

    protected virtual IEnumerator HitBug()
    {
        if (!isDie && !isHit)
        {
            SoundManager.Instance.PlayEffect(SoundIds.HitBug);
            isHit = true;
            yield return StartCoroutine(ShowBugKiller());
        }
    }

    public virtual IEnumerator KillBug()
    {
        if(!isDie)
        { 
            grid.killBugCount++;
            isDie = true;
            HideWarningSign();
            HideSleepEffect();
            BugRules.Reward(this, gold);
            yield return StartCoroutine(Vanish(caught: true));
            Destroy(this.gameObject);
        }
    }

    /// <summary>
    /// 잡히지 않은 채로 사라진다. 보상도 처치 기록도 없다.
    /// (아침이 된 잠든 벌레, 낮이 끝난 강화 해충의 큰 벌레)
    /// </summary>
    public void Leave()
    {
        if (isDie) return;
        isDie = true;
        HideSleepEffect();
        StartCoroutine(VanishThenDestroy());
    }

    private IEnumerator VanishThenDestroy()
    {
        yield return StartCoroutine(Vanish(caught: false));
        Destroy(gameObject);
    }

    protected IEnumerator ShowBugKiller()
    {
        bugKiller = Instantiate(s_bugKillerPrefab);
        if (s_mainCamera == null) s_mainCamera = Camera.main;
        Vector3 mousePos = s_mainCamera.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, 0));
        bugKiller.transform.position = new Vector3(mousePos.x + 0.3f, mousePos.y - 0.3f, transform.position.z);
        yield return new WaitForSeconds(0.1f);
        Destroy(bugKiller);
    }

    private IEnumerator FadeOut()
    {
        float f = 1;

        Renderer renderer = gameObject.GetComponent<SpriteRenderer>();
        while (f > 0)
        {
            f -= 0.1f;
            Color ColorAlhpa = renderer.material.color;
            ColorAlhpa.a = f;
            renderer.material.color = ColorAlhpa;
            yield return new WaitForSeconds(0.02f);
        }
    }

    private void PlayVanishEffect()
    {
        ParticlePrefab effect = Instantiate(vanishEffect, transform.position, Quaternion.identity).GetComponent<ParticlePrefab>();
        effect.PlayEffect();
    }

    private IEnumerator Vanish(bool caught)
    {
        // Preserve the existing removal and tutorial timing. A caught roach
        // pops during that interval. Morning still uses the quiet dissolve.
        bool pop = caught && roach != null && roach.IsVisible;
        if (!pop) PlayVanishEffect();
        float elapsedTime = 0f;
        while (elapsedTime < dissolveDuration)
        {
            elapsedTime += Time.deltaTime;
            if (pop)
            {
                roach.Catch(elapsedTime);
            }
            else
            {
                float lerpedDissolve = Mathf.Lerp(0f, 1.1f, elapsedTime / dissolveDuration);
                for (int i = 0; i < childMaterials.Length; i++)
                    childMaterials[i].SetFloat(ShaderProps.DissolveAmount, lerpedDissolve);
            }
            yield return null;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawCube(transform.position, new Vector3(hitRange * 2,hitRange * 2));
    }

    public IEnumerator CantHitForOneSecond() // 이걸 키면 1초동안 벌레가 터치되지 않습니다..
    {
        isHit = true;
        yield return new WaitForSeconds(1f);
        isHit = false;
    }
}
