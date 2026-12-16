using System.Globalization;
using System.Text;
using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;

namespace DotCharm.Bubbles.Paginator;

public enum PaginatorType
{
    Arabic = 0,
    Dots = 1,
}

public sealed class PaginatorKeyMap
{
    public KeyBinding PrevPage { get; set; } = new(KeyBinding.WithKeys("pgup", "left", "h"));
    public KeyBinding NextPage { get; set; } = new(KeyBinding.WithKeys("pgdown", "right", "l"));

    public static PaginatorKeyMap DefaultKeyMap() => new();
}

/// <summary>
/// Calculates pagination bounds and renders Arabic or dot-style page indicators.
/// </summary>
public sealed class PaginatorModel
{
    public PaginatorType Type { get; set; } = PaginatorType.Arabic;
    public int Page { get; set; }
    public int PerPage { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public string ActiveDot { get; set; } = "•";
    public string InactiveDot { get; set; } = "○";
    public string ArabicFormat { get; set; } = "{0}/{1}";
    public PaginatorKeyMap KeyMap { get; set; } = PaginatorKeyMap.DefaultKeyMap();

    public PaginatorModel(params Action<PaginatorModel>[] opts)
    {
        foreach (var opt in opts)
        {
            opt(this);
        }
    }

    public static PaginatorModel New(params Action<PaginatorModel>[] opts) => new(opts);

    public static Action<PaginatorModel> WithTotalPages(int totalPages) => m => m.TotalPages = totalPages;
    public static Action<PaginatorModel> WithPerPage(int perPage) => m => m.PerPage = perPage;

    public int SetTotalPages(int items)
    {
        if (items < 1 || PerPage < 1)
        {
            return TotalPages;
        }
        var n = items / PerPage;
        if (items % PerPage > 0)
        {
            n++;
        }
        TotalPages = n;
        return n;
    }

    public int ItemsOnPage(int totalItems)
    {
        if (totalItems < 1)
        {
            return 0;
        }
        var (start, end) = GetSliceBounds(totalItems);
        return end - start;
    }

    public (int Start, int End) GetSliceBounds(int length)
    {
        var start = Page * PerPage;
        var end = Math.Min(Page * PerPage + PerPage, length);
        return (start, end);
    }

    public void PrevPage()
    {
        if (Page > 0)
        {
            Page--;
        }
    }

    public void NextPage()
    {
        if (!OnLastPage)
        {
            Page++;
        }
    }

    public bool OnLastPage => Page == TotalPages - 1;
    public bool OnFirstPage => Page == 0;

    public (PaginatorModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (KeyMatcher.Matches(kp, KeyMap.NextPage))
            {
                NextPage();
            }
            else if (KeyMatcher.Matches(kp, KeyMap.PrevPage))
            {
                PrevPage();
            }
        }
        return (this, null);
    }

    public string View() => Type switch
    {
        PaginatorType.Dots => DotsView(),
        _ => ArabicView(),
    };

    private string DotsView()
    {
        var sb = new StringBuilder();
        for (var i = 0; i < TotalPages; i++)
        {
            sb.Append(i == Page ? ActiveDot : InactiveDot);
        }
        return sb.ToString();
    }

    private string ArabicView() =>
        string.Format(CultureInfo.InvariantCulture, ArabicFormat, Page + 1, TotalPages);
}
