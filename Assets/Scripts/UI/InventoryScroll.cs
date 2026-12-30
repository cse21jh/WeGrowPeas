using System;

/// <summary>나무판 안에서 어느 두 줄을 온전히 보여 줄지 결정한다. 시간은 초 단위다.</summary>
internal sealed class InventoryScroll
{
    public const int Columns = 12, Slot = 88, Pitch = 98, Padding = 21;
    public const int Height = 248, ClipTop = 12;
    public const float Duration = 0.275f;
    public int Rows { get; private set; }
    public bool CanScroll => Rows > 2;
    public int VisibleHeight => Rows == 0 ? 0 : CanScroll ? Height : ContentHeight;
    public float Offset { get; private set; }
    public float ArrowAlpha { get; private set; }
    public bool Up { get; private set; }
    public bool Moving => Offset != Destination;
    public int Page { get; private set; }

    // 한두 줄은 위아래 여백을 맞추고, 세 줄부터 다음 줄의 윗부분만 보인다.
    private int ContentHeight => 2 * Padding + (Rows - 1) * Pitch + Slot;
    private int LastPage => Math.Max(0, Rows - 2);
    private float Destination => CanScroll && Page == LastPage ? ContentHeight - Height : Page * Pitch;
    private int itemCount;
    private float startTime, from;

    public void SetCount(int count)
    {
        itemCount = Math.Max(0, count);
        int rows = (itemCount + Columns - 1) / Columns;
        if (Rows == rows) return;
        Rows = rows;
        Page = Math.Min(Page, LastPage);
        Offset = Destination;
        Up = CanScroll && Page == LastPage;
        ArrowAlpha = CanScroll ? 1 : 0;
    }

    public void Step(int direction, float now) => Move(Page + Math.Sign(direction), now);

    public void Reveal(int index, float now)
    {
        if (!CanScroll || index < 0 || index >= itemCount) return;
        int row = index / Columns;
        if (row < Page) Move(row, now);
        else if (row > Page + 1) Move(row - 1, now);
    }

    private void Move(int page, float now)
    {
        page = Math.Max(0, Math.Min(LastPage, page));
        if (page == Page) return;
        from = Offset;
        startTime = now;
        Page = page;
    }

    public void Tick(float now)
    {
        if (!CanScroll) return;
        if (!Moving)
        {
            ArrowAlpha = 1;
            Up = Page == LastPage;
            return;
        }
        float t = Math.Max(0, Math.Min(1, (now - startTime) / Duration));
        float ease = t * t * (3 - 2 * t);
        Offset = t >= 1 ? Destination : from + (Destination - from) * ease;
        float distance = 2 * ease - 1;
        ArrowAlpha = distance * distance;
        if (t >= .5f) Up = Page == LastPage;
    }
}
