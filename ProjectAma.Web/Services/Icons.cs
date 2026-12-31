using Microsoft.AspNetCore.Html;

namespace ProjectAma.Web.Services;

// The one icon set of the site: outlines from Lucide (lucide.dev, ISC licence), drawn with the text colour.
// In a view: @Icons.Svg("house"). Icons are decoration, so the text or aria-label next to them says what they mean.
public static class Icons
{
    private static readonly Dictionary<string, string> Shapes = new()
    {
        ["house"] = """<path d="M15 21v-8a1 1 0 0 0-1-1h-4a1 1 0 0 0-1 1v8"/><path d="M3 10a2 2 0 0 1 .709-1.528l7-6a2 2 0 0 1 2.582 0l7 6A2 2 0 0 1 21 10v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>""",
        ["calendar"] = """<path d="M8 2v4M16 2v4M3 10h18"/><rect width="18" height="18" x="3" y="4" rx="2"/><path d="M8 14h.01M12 14h.01M16 14h.01M8 18h.01M12 18h.01M16 18h.01"/>""",
        ["list"] = """<path d="M13 5h8M13 12h8M13 19h8"/><path d="m3 17 2 2 4-4"/><path d="m3 7 2 2 4-4"/>""",
        ["revise"] = """<path d="M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8"/><path d="M3 3v5h5"/>""",
        ["building"] = """<path d="M6 22V4a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2v18Z"/><path d="M6 12H4a2 2 0 0 0-2 2v6a2 2 0 0 0 2 2h2"/><path d="M18 9h2a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2h-2"/><path d="M10 6h4M10 10h4M10 14h4M10 18h4"/>""",
        ["layers"] = """<path d="M12.83 2.18a2 2 0 0 0-1.66 0L2.6 6.08a1 1 0 0 0 0 1.83l8.58 3.91a2 2 0 0 0 1.66 0l8.58-3.9a1 1 0 0 0 0-1.83z"/><path d="M2 12a1 1 0 0 0 .58.91l8.6 3.91a2 2 0 0 0 1.65 0l8.58-3.9A1 1 0 0 0 22 12"/><path d="M2 17a1 1 0 0 0 .58.91l8.6 3.91a2 2 0 0 0 1.65 0l8.58-3.9A1 1 0 0 0 22 17"/>""",
        ["user"] = """<circle cx="12" cy="8" r="5"/><path d="M20 21a8 8 0 0 0-16 0"/>""",
        ["sliders"] = """<path d="M10 5H3M12 19H3M14 3v4M16 17v4M21 12h-9M21 19h-5M21 5h-7M8 10v4M8 12H3"/>""",
        ["sun"] = """<circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M6.34 17.66l-1.41 1.41M19.07 4.93l-1.41 1.41"/>""",
        ["moon"] = """<path d="M20.985 12.486a9 9 0 1 1-9.473-9.472c.405-.022.617.46.402.803a6 6 0 0 0 8.268 8.268c.344-.215.825-.004.803.401"/>""",
        ["arrow-up-right"] = """<path d="M7 7h10v10M7 17 17 7"/>""",
        ["arrow-right"] = """<path d="M5 12h14M12 5l7 7-7 7"/>""",
        ["arrow-left"] = """<path d="M19 12H5M12 19l-7-7 7-7"/>""",
        ["search"] = """<path d="m21 21-4.34-4.34"/><circle cx="11" cy="11" r="8"/>""",
        ["log-out"] = """<path d="m16 17 5-5-5-5M21 12H9M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/>""",
        ["lock"] = """<rect width="18" height="11" x="3" y="11" rx="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/>""",
        ["upload"] = """<path d="M12 3v12M17 8l-5-5-5 5M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/>""",
        ["download"] = """<path d="M12 15V3M7 10l5 5 5-5M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/>""",
        ["plus"] = """<path d="M5 12h14M12 5v14"/>""",
        ["trash"] = """<path d="M3 6h18M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"/>""",
        ["bulb"] = """<path d="M15 14c.2-1 .7-1.7 1.5-2.5 1-.9 1.5-2.2 1.5-3.5A6 6 0 0 0 6 8c0 1 .2 2.2 1.5 3.5.7.7 1.3 1.5 1.5 2.5M9 18h6M10 22h4"/>""",
        ["help"] = """<circle cx="12" cy="12" r="10"/><path d="M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3M12 17h.01"/>""",
        ["route"] = """<circle cx="6" cy="19" r="3"/><path d="M9 19h8.5a3.5 3.5 0 0 0 0-7h-11a3.5 3.5 0 0 1 0-7H15"/><circle cx="18" cy="5" r="3"/>""",
        ["levels"] = """<path d="M5 21v-6M12 21V9M19 21V3"/>""",
        ["window"] = """<rect x="2" y="4" width="20" height="16" rx="2"/><path d="M10 4v4M2 8h20M6 4v4"/>""",
        ["check"] = """<path d="M20 6 9 17l-5-5"/>""",
        ["code"] = """<path d="m16 18 6-6-6-6M8 6l-6 6 6 6"/>""",
        ["warning"] = """<circle cx="12" cy="12" r="10"/><path d="M12 8v4M12 16h.01"/>"""
    };

    public static IHtmlContent Svg(string name, string? css = null) => new HtmlString(
        $"""<svg class="icon {css}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">{Shapes[name]}</svg>""");

    // The three staggered lines of the site's mark, also used in favicon.svg.
    public static readonly IHtmlContent Mark = new HtmlString(
        """<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" aria-hidden="true"><path d="M3 5h5M3 12h11M3 19h18"/></svg>""");

    // A chevron made of dots, for .btn-arrow.
    public static readonly IHtmlContent Dots = new HtmlString(
        """<svg class="dots" viewBox="0 0 18 18" aria-hidden="true"><circle cx="5" cy="2.5" r="1.4"/><circle cx="5" cy="15.5" r="1.4"/><circle cx="9" cy="5.7" r="1.4"/><circle cx="9" cy="12.3" r="1.4"/><circle cx="13" cy="9" r="1.4"/></svg>""");
}
