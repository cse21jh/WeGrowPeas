using System;
using System.Collections.Generic;

/// <summary>
/// 기기 공용 설정(settings.json). 프로필을 바꿔도 유지된다.
/// 각 시스템은 값을 따로 들고 있지 말고 <see cref="Data"/>를 직접 읽고 쓴다.
/// 처음 접근할 때 파일에서 읽으므로 매니저 초기화 순서와 무관하다.
/// </summary>
public static class DeviceSettings
{
    private static SettingsData _data;

    public static SettingsData Data
    {
        get
        {
            if (_data == null && !SaveIO.TryRead(ProfileStore.SettingsPath, out _data))
                _data = new SettingsData();
            return _data;
        }
    }

    public static void Save()
    {
        Data.version = SettingsData.CurrentVersion;
        SaveIO.Write(ProfileStore.SettingsPath, Data);
    }

    /// <summary>파일이 아직 없을 때만 값을 채운다. (프로필 도입 전 세이브에서 옮겨올 때)</summary>
    public static void SeedIfMissing(SettingsData seed)
    {
        if (seed == null || SaveIO.Exists(ProfileStore.SettingsPath)) return;
        _data = seed;
        Save();
    }
}

public enum TraitBubbleStyle { Separate, Rectangle, Circle }

[Serializable]
public class SettingsData
{
    public const int CurrentVersion = 4;
    public const float MaxTraitBubbleMotion = 1.5f;

    public int version;

    public float bgmVolume = 0.05f;
    public float effectVolume = 0.3f;

    /// <summary>교배 결과 팝업 표시.</summary>
    public bool showBreedPopup = false;

    public TraitBubbleStyle traitBubbleStyle = TraitBubbleStyle.Separate;
    /// <summary>형질 말풍선의 흔들림 배율. 0은 끄기, 1은 기본 강도.</summary>
    public float traitBubbleMotion = 1f;

    /// <summary>이미 읽은 메시지도 알림음 재생.</summary>
    public bool playAlarmForSeenMessages = true;

    /// <summary>마우스 주변 말풍선 투명도. 0은 효과 없음, 1은 완전히 투명.</summary>
    public float speechBubblePointerTransparency = 0f;

    /// <summary>표시 언어 코드(<see cref="Loc"/>). 비어 있으면 원문 언어를 쓴다.</summary>
    public string language = "";

    /// <summary>그래픽 품질(<see cref="GraphicsQualityLevel"/>). -1이면 기기 사양으로 자동 선택한다.</summary>
    public int graphicsQuality = GraphicsQuality.Auto;

    /// <summary>무한 모드(테스트). 켜져 있으면 엔딩 뒤에도 계속할 수 있다.</summary>
    public bool endlessModeEnabled = false;

    /// <summary>바꾼 단축키. 비어 있으면 기본 키를 쓴다.</summary>
    public List<KeyBindingEntry> keyBindings = new();

    /// <summary>미설정(null)이면 프로젝트의 기존 그래픽 기본값을 그대로 사용한다.</summary>
    public DisplaySettingsData display;
}

[Serializable]
public class DisplaySettingsData
{
    public int width;
    public int height;
    public int fullScreenMode = -1;
    public int qualityLevel = -1;
    public int vSyncCount = -1;
    public int frameRate;
}

[Serializable]
public class KeyBindingEntry
{
    public string action;
    public int key;
}
