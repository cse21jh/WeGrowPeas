using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum WaveType
{
    Aging,
    Pest,
    Wind,
    Flood,
    HeavyRain,
    Cold,
    Drought,
    Heat,
    None
}

public abstract class Wave
{
    public virtual WaveType WaveType=> WaveType.None;
    public virtual string WaveName => WavePalette.GetName(WaveType);
    public virtual string WaveDescription => null;
    /// <summary>강화 웨이브 날에 타이머 말풍선으로 예고하는 문구. 기믹이 없는 웨이브는 null.</summary>
    public virtual string GimmickDescription => null;
    public virtual string WaveSoundString => null;
    
    public static int NumberOfWave = 8;
}
