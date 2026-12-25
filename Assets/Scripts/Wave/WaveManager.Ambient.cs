using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 강화 웨이브 날의 낮에 흐르는 잔잔한 이펙트.
/// 새 이펙트를 만들지 않고, 밤으로 넘어갈 때 나오는 웨이브 이펙트의 입자를 조금만 내보낸다.
/// 화면 흔들림, 조명, 풀과 눈의 머티리얼처럼 화면 전체를 바꾸는 것은 건드리지 않는다.
/// 홍수만 다르다. 화면을 쓸고 가는 물을 줄여 쓰지 않고, 물에 잠기는 가로줄부터 화면 아래쪽을 얕은 물로 따로 덮는다.
/// </summary>
public partial class WaveManager
{
    [Space(10)]
    [Header("강화 웨이브 날 낮의 잔잔한 이펙트 (웨이브 이펙트의 입자 양에 곱하는 값)")]
    [SerializeField, Range(0f, 1f)] private float ambientWind = 0.4f;
    [SerializeField, Range(0f, 1f)] private float ambientPest = 0.06f;
    [SerializeField, Range(0f, 1f)] private float ambientCold = 0.05f;
    [SerializeField, Range(0f, 1f)] private float ambientRain = 0.12f; // 비가 짙으면 번개 경고가 묻힌다
    [SerializeField, Range(0f, 1f)] private float ambientDrought = 0.25f;
    [SerializeField, Range(0f, 1f)] private float ambientHeat = 0.3f;

    // 틀어 둔 입자의 원래 값. 낮이 끝나면 되돌려야 밤의 웨이브 이펙트가 원래대로 나온다.
    private struct AmbientParticle
    {
        public ParticleSystem system;
        public float rate;
        public bool loop;
    }

    private readonly List<AmbientParticle> ambientParticles = new List<AmbientParticle>();
    private readonly List<GameObject> ambientActivated = new List<GameObject>(); // 꺼져 있던 것을 켜 둔 오브젝트
    private bool ambientWindMirrored;
    private bool ambientHeatHaze;
    private Color heatHazeColorBefore;
    private FloodWaterVisual ambientFloodWater; // 잠기는 가로줄부터 화면 아래쪽을 덮어 둔 물

    /// <summary>오늘 웨이브의 이펙트를 잔잔하게 틀어 둔다. <see cref="StopAmbient"/>를 부를 때까지 이어진다.</summary>
    /// <param name="windFromLeft">바람 웨이브일 때만 쓴다. 강화된 바람이 불어오는 쪽.</param>
    public void StartAmbient(WaveType type, bool windFromLeft = true)
    {
        StopAmbient();

        switch (type)
        {
            case WaveType.Wind:
                if (!windFromLeft) MirrorWind();
                foreach (ParticleSystem wind in windEffects) PlayAmbient(wind.gameObject, ambientWind);
                break;

            case WaveType.Flood:
                ShowFloodWater();
                break;

            case WaveType.Pest:
                PlayAmbient(grassHopper, ambientPest);
                PlayAmbient(shadow, ambientPest);
                break;

            case WaveType.Cold:
                PlayAmbient(snowEffect.gameObject, ambientCold);
                break;

            case WaveType.HeavyRain:
                PlayAmbient(rainEffect.gameObject, ambientRain);
                break;

            case WaveType.Drought:
                PlayAmbient(droughtEffect, ambientDrought);
                break;

            case WaveType.Heat:
                ambientHeatHaze = true;
                heatHazeColorBefore = heatDistortionSprite.color;
                heatDistortionSprite.color = new Color(heatDistortionColor.r, heatDistortionColor.g, heatDistortionColor.b, ambientHeat);
                PlayAmbient(heatEffect, ambientHeat);
                break;
        }
    }

    /// <summary>잔잔한 이펙트를 끄고 이펙트들을 원래 값으로 되돌린다. 틀어 둔 것이 없으면 아무 일도 없다.</summary>
    public void StopAmbient()
    {
        foreach (AmbientParticle particle in ambientParticles)
        {
            if (particle.system == null) continue;
            particle.system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particle.system.main;
            main.loop = particle.loop;
            ParticleSystem.EmissionModule emission = particle.system.emission;
            emission.rateOverTimeMultiplier = particle.rate;
        }
        ambientParticles.Clear();

        foreach (GameObject effect in ambientActivated)
            if (effect != null) effect.SetActive(false);
        ambientActivated.Clear();

        if (ambientWindMirrored) MirrorWind(); // 한 번 더 뒤집으면 원래대로다

        if (ambientHeatHaze)
        {
            ambientHeatHaze = false;
            heatDistortionSprite.color = heatHazeColorBefore;
        }

        if (ambientFloodWater != null) ambientFloodWater.Recede(); // 물이 빠지면 스스로 사라진다
        ambientFloodWater = null;
    }

    // 강화 홍수가 잠기게 하는 가로줄(WaveGimmickConfig.floodRow)부터 화면 아래쪽을 얕은 물로 덮는다
    // 그 줄보다 아래에 있는 줄도 함께 덮이므로, 잠기는 줄을 맨 아랫줄이 아닌 줄로 바꾸면 그림과 규칙이 어긋난다
    private void ShowFloodWater()
    {
        int row = WaveGimmickRules.Config.floodRow - 1;
        if (row < 0 || row >= PlantBoard.RowCount) return;

        FloodWaterVisual prefab = Resources.Load<FloodWaterVisual>(ResourcePaths.WaveGimmickFloodWaterPrefab);
        if (prefab == null)
        {
            Debug.LogWarning($"[WaveGimmick] 홍수 물 프리팹이 없습니다: Resources/{ResourcePaths.WaveGimmickFloodWaterPrefab}");
            return;
        }

        ambientFloodWater = Instantiate(prefab);
        ambientFloodWater.Cover(GameManager.Instance.grid.GetSoilTransform(row).position);
    }

    // 바람 이펙트는 왼쪽에서 오른쪽으로 불게 만들어져 있다. 화면 가운데를 기준으로 좌우를 뒤집어 오른쪽에서 불게 한다.
    private void MirrorWind()
    {
        ambientWindMirrored = !ambientWindMirrored;
        foreach (ParticleSystem wind in windEffects)
        {
            Transform effect = wind.transform;
            Vector3 position = effect.position;
            effect.position = new Vector3(-position.x, position.y, position.z);
            effect.Rotate(0f, 180f, 0f, Space.World);
        }
    }

    // 이펙트 아래의 입자를 전부 amount만큼만, 끊기지 않게 내보낸다
    private void PlayAmbient(GameObject effect, float amount)
    {
        if (effect == null) return;

        // 켜지면서 스스로 재생되는 이펙트도 있어서, 값을 먼저 바꾸고 켠다
        foreach (ParticleSystem system in effect.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = system.main;
            ParticleSystem.EmissionModule emission = system.emission;
            ambientParticles.Add(new AmbientParticle { system = system, rate = emission.rateOverTimeMultiplier, loop = main.loop });

            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            main.loop = true;
            emission.rateOverTimeMultiplier *= amount;
        }

        if (!effect.activeSelf)
        {
            effect.SetActive(true);
            ambientActivated.Add(effect);
        }

        foreach (ParticleSystem system in effect.GetComponentsInChildren<ParticleSystem>(true))
            system.Play(false);
    }
}
