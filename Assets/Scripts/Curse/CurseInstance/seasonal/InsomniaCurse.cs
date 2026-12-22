using UnityEngine;

// 206 불면증: 밤 자유시간이 짧아짐(배율).
// 본편의 밤에 제한 시간이 없어진 뒤로는 이 배율을 읽는 곳이 없고, 저주 추첨에서도 빠져 있다(CurseBoard.IsRetired).
public class InsomniaCurse : CurseInstance
{
    public InsomniaCurse(CurseScriptable data, int level, CurseBoard board) : base(data, level, board) { }

    public override void Activate()
    {
        GameRun.Curse.InsomniaFreeTimeRatio = (Lv != null ? Lv.valueA : 100f) / 100f;
    }

    public override void Deactivate()
    {
        GameRun.Curse.InsomniaFreeTimeRatio = 1f;
    }
}
