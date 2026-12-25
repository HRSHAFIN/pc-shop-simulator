namespace PCShop.Sim;

/// <summary>What customers write about the shop. Many versions of each opinion, so that the reviews do not repeat themselves.</summary>
public sealed partial class World
{
    // {one} is the thing they came for, such as "a graphics card"; {kind} its category, such as "graphics cards".
    private static readonly string[] FitGood =
    [
        "They had exactly what I needed.", "Came for {one}, left with the right one.", "Found {one} within two minutes.", "The shelves are full and sorted. I found what I wanted.", "Good choice of {kind}. Rare these days.",
        "In stock, which is more than the big chains manage.", "I had a list. They had everything on it.", "Everything I came for in one trip.", "The {kind} are sorted so that even I found the right one.",
    ];
    private static readonly string[] FitBad =
    [
        "They didn't have what I was looking for.", "Came for {one}. No luck.", "The shelf for {kind} was half empty.", "Nice people, but not much to choose from.", "I had to settle for second best.",
        "I'll call ahead next time. This trip was for nothing.", "A bigger choice of {kind} would help.", "They were out of the one I wanted.",
    ];
    private static readonly string[] PriceGood =
    [
        "Fair prices.", "Cheaper than the big store across town.", "I compared online first. This was a good deal.", "My wallet survived, thank you.", "Honest prices, no tricks.", "Paid less than I had feared.", "Good value for {one}.", "The price on the label was the price I paid. Refreshing.",
    ];
    private static readonly string[] PriceBad =
    [
        "Too expensive for what it is.", "I saw the same thing online for less.", "Good goods, painful prices.", "I looked twice at the price of {one}.", "Somebody should check what others charge.", "I would come more often if it cost less.", "The {kind} cost more here than elsewhere.",
    ];
    private static readonly string[] WaitGood =
    [
        "No waiting at all.", "In and out in five minutes.", "I was served right away.", "Quick at the till. My lunch break says thank you.", "No line, no fuss.", "Fast checkout.", "The line looked long but moved quickly.",
    ];
    private static readonly string[] WaitBad =
    [
        "I waited forever at the till.", "One till for all these people. Why?", "The line hardly moved.", "Bring a book for the line.", "I nearly gave up at the till.", "My parking ticket ran out while I stood in line.", "Please open a second till.",
    ];
    private static readonly string[] HelpGood =
    [
        "Friendly people who know their stuff.", "They asked what I use my PC for and then found the right part.", "Real advice, no sales talk.", "Finally someone who explains things without showing off.", "They took time for my questions.",
        "They talked me out of a part I didn't need. That's rare.", "I know nothing about {kind}. Now I know a little.", "Good advice, and a smile with it.",
    ];
    private static readonly string[] HelpBad =
    [
        "Nobody helped me.", "I stood there with a question and nobody came.", "They could use one more person on the floor.", "I had to find everything myself.", "I waved for help. I might as well have waved at the {kind}.", "Nobody had time to explain the {kind} to me.",
    ];
    private static readonly string[] LookGood =
    [
        "Lovely shop, nice to look around.", "Clean, bright and tidy.", "It smells of new hardware. I love it.", "You can tell that somebody cares about this place.", "Everything has a price label. Thank you!", "Our kids want to come back for the rubber duck.", "I only wanted to look around. I stayed half an hour.",
    ];
    private static readonly string[] LookBad =
    [
        "The shop could use some care.", "A bit empty inside.", "It looks as if they were still moving in.", "It does the job, but it isn't pretty.", "A plant or two wouldn't hurt.", "Half of the shelves were bare.",
    ];
    private static readonly string[] JobGood =
    [
        "My old PC runs like new again.", "They found the fault that two others had missed.", "Built me a PC I could never have put together myself.", "They told me what was wrong and what it would cost, and then they fixed it.", "Quiet, fast, and the cables are tidy. Great work.",
        "Brought it in broken, took it home working. That's all I ask.", "They tested everything before I took it home.",
    ];
    private static readonly string[] JobBad = ["It took longer than they said.", "It works again, but I had to wait for it.", "Good work, bad timing.", "I had hoped to get it back sooner."];
    private static readonly string[] WebLate = ["It took far too long.", "Ordered for the weekend, came after it.", "Good goods, slow shipping.", "I checked the tracking page more often than my mail."];
    private static readonly string[] WebLocal = ["Brought to my door by someone from the shop, on the same day!", "A friendly face at the door instead of a van in second row.", "Ordered at lunch, unpacked before dinner.", "They even carried it up the stairs."];
    private static readonly string[] Insulted = ["They took me for a thief. I had only been looking!", "I had to empty my bag in front of everybody. I had done nothing.", "Accused of stealing. Never again."];
    private static readonly string[] TradeGood = ["Sold them {one} I no longer needed. Fair and quick.", "They tested my old part and paid me on the spot.", "Better than letting it gather dust. Good price for used {kind}."];
    private static readonly string[] OrderGood = ["Our company ordered here. Everything was ready on time.", "One order, one invoice, everything complete. We will order again."];
    private static readonly string[] WebCard = ["Fast, well packed, and a kind note inside.", "The thank-you card made me smile.", "Packed like a gift.", "A small shop that writes a card. I'll order again."];
    private static readonly string[] WebGood = ["Came quickly and works.", "Arrived sooner than expected. All good.", "Does what it should, and the box was in good shape.", "Easy to order, quick to arrive.", "{One}, as described. Happy with it."];
    private static readonly string[] WebBroken = ["Arrived broken. At least the refund was quick.", "Damaged on the way. They paid me back without a fuss."];
    private static readonly string[] WebLoose = ["Arrived broken. There was no padding in the box!", "It rattled in the box and was broken inside. Use some padding!"];
    private static readonly string[] WebNever = ["Never sent my order. I had to cancel.", "Order accepted, then nothing for days. Cancelled."];

    /// <summary>Picks a sentence that is not among the latest reviews. Uses no random stream, so words never change the course of the game.</summary>
    private string Words(string[] list, int seed, string category = "")
    {
        int start = (int)((uint)(seed * 7919 + S.Day * 31 + S.Reviews.Count) % (uint)list.Length);
        string text = list[start];
        for (int i = 0; i < list.Length; i++)
        {
            string t = Fill(list[(start + i) % list.Length], category);
            if (i == 0) text = t;
            if (S.Reviews.Take(24).Any(r => r.Text.Contains(t))) continue;
            return t;
        }
        return text;
    }

    private static string Fill(string text, string category)
    {
        if (!text.Contains('{')) return text;
        string one = category == "" ? "something small" : GameData.One(category), kind = category == "" ? "parts" : GameData.InText(category);
        return text.Replace("{one}", one).Replace("{One}", char.ToUpperInvariant(one[0]) + one[1..]).Replace("{kind}", kind);
    }

    private string WhyText(Customer c, double score)
    {
        if (c.Visit == "sell") return Words(TradeGood, c.Id, c.Wants[0].Category);
        if (c.Visit == "order") return Words(OrderGood, c.Id);
        if (c.Visit == "collect") return c.Wait < 0.75 ? Words(JobBad, c.Id) : Words(JobGood, c.Id);
        string cat = (c.Wants.Find(w => w.Done == c.Bought) ?? c.Wants.FirstOrDefault())?.Category ?? "";
        (double V, string[] Good, string[] Bad)[] parts = [(c.Fit, FitGood, FitBad), (c.PriceFeel, PriceGood, PriceBad), (c.Wait, WaitGood, WaitBad), (c.Service, HelpGood, HelpBad), (c.Quality, LookGood, LookBad)];
        // Several things may have been equally good: people do not all mention the same one.
        var high = parts.Where(p => p.V >= parts.Max(x => x.V) - 0.12).ToList();
        var best = high[(int)((uint)(c.Id * 13 + S.Day) % (uint)high.Count)];
        var worst = parts.MinBy(p => p.V);
        string good = Words(best.Good, c.Id, cat), bad = Words(worst.Bad, c.Id + 5, cat);
        return score >= 78 ? good + (worst.V < 0.45 ? " " + bad : "") : score >= 55 ? $"{good} {bad}" : bad;
    }
}
