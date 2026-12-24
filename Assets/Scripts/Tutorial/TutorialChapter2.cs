using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class TutorialChapter2 : TutorialChapter
{
    public override int ChapterNumber => 2;
    public override int FinalStage => 20;
    protected override IEnumerable<string> PracticeTriggers => new[] { "day03.shop", "day11.bugs", "day16.quests" };
    protected override string[] RequiredMessages => new[]
    {
        "day01.start", "day03.shop", "day07.pest", "day11.bugs", "day13.flood", "day16.quests"
    };

    private Plant newTraitPlant;

    protected override List<GeneticTrait> InitialTraits(int index)
    {
        var traits = new List<GeneticTrait>
        {
            new GeneticTrait(TraitType.NaturalDeath, 0.6f + index * 0.05f, 2, 0f)
        };
        if (index >= 2) traits.Add(new GeneticTrait(TraitType.Wind, 0.75f, 2, 0f));
        return traits;
    }

    protected override IEnumerator StartDay(int stage)
    {
        yield return base.StartDay(stage);
        // 새 웨이브가 처음 오기 3일 전에 그 형질을 지닌 식물을 준다. 바람은 시작 식물이 이미 지니고 있다.
        if (stage == 7)
        {
            yield return GiveNewTraitPlant(WaveType.Pest, "day07.pest"); // 해충은 10일차에 처음 온다
        }
        else if (stage == 13)
        {
            yield return GiveNewTraitPlant(WaveType.Flood, "day13.flood"); // 홍수는 16일차에 처음 온다
        }
        else if (stage == 11)
        {
            yield return PracticeCatchingBug();
        }
        else if (stage == 16)
        {
            questsUnlocked = true;
            RefreshPhoneAccess();
            game.requestManager.StartNewCycle(stage);
            var requestUI = FindAnyObjectByType<RequestUI>(FindObjectsInactive.Include);
            yield return PlayPractice("day16.quests",
                new PracticeGoal("open_quests", () => IsPhoneAppOpen(AppKey.Quest),
                    () => HighlightPhoneApp(PhoneManager.MENU_INDEX_QUEST)),
                new PracticeGoal("inspect_quest", () => IsPhoneAppOpen(AppKey.Quest) && requestUI.HasExpandedRequest));
        }
    }

    private IEnumerator GiveNewTraitPlant(WaveType wave, string messages)
    {
        newTraitPlant = GivePlantFor(wave);
        yield return PlayMessages(messages);
    }

    protected override IEnumerator StartFreeTime(int stage)
    {
        if (stage != 3) yield break;
        shopUnlocked = true;
        RefreshPhoneAccess();
        game.shopManager.AddDailyRerollCount(1);
        int rerollsBefore = ShopCanvas.SuccessfulRerolls;
        yield return PlayPractice("day03.shop",
            new PracticeGoal("open_shop", () => IsPhoneAppOpen(AppKey.Shop),
                () => HighlightPhoneApp(PhoneManager.MENU_INDEX_SHOP)),
            new PracticeGoal("inspect_shop_item", () => IsPhoneAppOpen(AppKey.Shop) && ShopCanvas.IsItemDetailOpen),
            new PracticeGoal("reroll_shop", () => ShopCanvas.SuccessfulRerolls > rerollsBefore,
                () => { if (IsPhoneAppOpen(AppKey.Shop) && !ShopCanvas.IsItemDetailOpen) Highlight(ShopCanvas.RerollRect); }));
    }

    protected override void DrawMessageHighlights(string messageId)
    {
        switch (messageId)
        {
            case "m002": // 다시 사용할 수 있는 기본 도구
                HighlightPhone();
                HighlightShovel();
                break;
            case "m005":
            case "m006":
            case "m021":
            case "m017":
                HighlightPracticeBug();
                break;
            case "m022": // 해충에 강한 식물
            case "m023": // 홍수에 강한 식물
                Highlight(newTraitPlant);
                break;
            case "m003": // 상점 안내
            case "m007": // 퀘스트 안내
                HighlightPhone();
                break;
        }
    }

    protected override WaveType WaveAt(int stage)
    {
        if (stage < 1 || stage > FinalStage) return WaveType.None;
        if (stage < 5 || stage % 2 != 0) return WaveType.Aging;
        if (stage < 10) return WaveType.Wind;
        if (stage < 15) return WaveType.Pest;
        return WaveType.Flood;
    }
}
