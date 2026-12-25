using System.Text.Json.Serialization;

namespace PCShop.Sim;

// The numbers of the business. They come from the tables in Game/Data; amounts are whole Taka. The words that belong to an entry are in the language tables under its id.

public sealed record Campaign(string Id, Taka Price, int Days, double Visitors, int Level) { [JsonIgnore] public Msg Name => T($"campaign.{Id}.name"); [JsonIgnore] public Msg Text => T($"campaign.{Id}.text"); }
public sealed record LoanOffer(string Id, Taka Amount, double Interest, int Days, int Level) { [JsonIgnore] public Msg Name => T($"loan.{Id}"); }
public sealed record Goal(string Id, string Counter, int Target, Taka Reward, int Xp) { [JsonIgnore] public Msg Title => T($"goal.{Id}.title"); [JsonIgnore] public Msg Hint => T($"goal.{Id}.hint"); }
public sealed record Expansion(string Id, int Stage, Taka Price, int Level) { [JsonIgnore] public Msg Name => T($"expansion.{Id}.name"); [JsonIgnore] public Msg Text => T($"expansion.{Id}.text"); }
public sealed record Finish(string Kind, string Id, Taka Price, int Appeal) { [JsonIgnore] public Msg Name => T($"finish.{Kind}.{Id}"); }
/// <summary>A better tool. Bought once, it lies ready at every place where that work is done.</summary>
public sealed record Tool(string Id, Taka Price, int Level) { [JsonIgnore] public Msg Name => T($"tool.{Id}.name"); [JsonIgnore] public Msg Text => T($"tool.{Id}.text"); }
public sealed record ShipBox(string Id, float W, float H, float D, Taka Cost) { [JsonIgnore] public Msg Name => T($"box.{Id.ToLowerInvariant()}"); }
public sealed record ShipMethod(string Id, Taka Charge, Taka Cost, int DaysMin, int DaysMax) { [JsonIgnore] public Msg Name => T($"shipping.{Id}"); }
public sealed record Role(string Id, Taka Wage, int Level)
{
    [JsonIgnore] public Msg Name => T($"role.{Id}.name");
    /// <summary>The name inside a sentence.</summary>
    [JsonIgnore] public Msg InText => T($"role.{Id}.in-text");
    [JsonIgnore] public Msg Text => T($"role.{Id}.text");
}
public sealed record Supplier(string Id, string Name, double Price, int DaysMin, int DaysMax, Taka MinOrder, Taka Fee, double Faulty, double Late, double Careless, double Pays, int Level, bool Used = false, bool Premium = false, string[]? Only = null) { [JsonIgnore] public Msg Text => T($"supplier.{Id}"); }
/// <summary>Something that may be in the news and moves the market.</summary>
public sealed record NewsStory(string Id, string Kind, int Days, string Category = "", string Brand = "", double Demand = 1, double Supply = 1, double Visitors = 1);

/// <summary>Many things a company may order at once: two kinds of goods, with the smallest and largest number of each.</summary>
public sealed record CompanyWish(string Id, string A, int MinA, int MaxA, string B, int MinB, int MaxB) { [JsonIgnore] public Msg Text => T($"wish.{Id}"); }

/// <summary>What an item that is not new any more is worth: so many percent less than a new one, with a warranty of so many days at most, and how readily shoppers take it.</summary>
public sealed record ConditionRule(int Off, int Warranty, double Trust);
public sealed record StartCash(Taka Career, Taka Sandbox);
public sealed record Utilities(Taka Base, double PerKwh, double Hours);
public sealed record Overdraft(Taka Fee, double Share, int Days, Taka RescueExtra, double RescueInterest, int RescueDays);
/// <summary>What work in the workshop costs the customer, by the kind of work.</summary>
public sealed record Labour(Taka Repair, Taka Build, Taka Software, Taka Cleaning, Taka Replace, Taka Upgrade, Taka Plug);
/// <summary>What a customer will spend on parts: a base and more for each level of the shop.</summary>
public sealed record JobBudget(Taka Base, Taka PerLevel) { public Taka At(int level) => Base + PerLevel * level; }
public sealed record JobBudgets(JobBudget Repair, JobBudget Upgrade, JobBudget LaptopRepair, JobBudget LaptopUpgrade);
public sealed record LetterCosts(Taka Door, Taka Aircon, Taka School, Taka Blog, Taka Fine);
public sealed record Insurance(Taka Base, Taka PerStage, double Pays);

/// <summary>economy.json</summary>
public sealed class Economy
{
    public required StartCash StartCash { get; init; }
    /// <summary>Rent for a day by the size of the shop, from stage 1.</summary>
    public required Taka[] Rent { get; init; }
    public required Utilities Utilities { get; init; }
    public required Overdraft Overdraft { get; init; }
    public required LoanOffer[] Loans { get; init; }
    public required Campaign[] Campaigns { get; init; }
    public required int[] LevelXp { get; init; }
    public required Goal[] Goals { get; init; }
    public required Expansion[] Expansions { get; init; }
    public required Finish[] Finishes { get; init; }
    public required Tool[] Tools { get; init; }
    public required ShipBox[] Boxes { get; init; }
    public required Taka Padding { get; init; }
    public required Taka WrapPaper { get; init; }
    public required ShipMethod[] Shipping { get; init; }
    public required Labour Labour { get; init; }
    public required JobBudgets Budgets { get; init; }
    /// <summary>What a broken part is worth as scrap.</summary>
    public required Taka Scrap { get; init; }
    /// <summary>Rules for goods that are not new, by condition.</summary>
    public required Dictionary<Condition, ConditionRule> Conditions { get; init; }
    public required LetterCosts Letters { get; init; }
    public required Insurance Insurance { get; init; }
    public required Taka LoyaltyCards { get; init; }
}

/// <summary>staff.json: what people earn and what they learn.</summary>
public sealed class StaffTable
{
    public required int FirstLevel { get; init; }
    public required Role[] Roles { get; init; }
    /// <summary>The wage of somebody with this skill is the wage of the job times (base + skill times per skill).</summary>
    public required double PayBase { get; init; }
    public required double PayPerSkill { get; init; }
    public required double SeniorPay { get; init; }
    public required Taka TrainingBase { get; init; }
    public required Taka TrainingPerSkill { get; init; }

    public Role Role(string id) => Array.Find(Roles, r => r.Id == id) ?? throw new KeyNotFoundException("Unknown role " + id);
    /// <summary>What somebody with this job and skill usually earns a day.</summary>
    public Taka Wage(string role, int skill, bool senior = false) => (Role(role).Wage * ((PayBase + PayPerSkill * skill) * (senior ? SeniorPay : 1))).To(10);
}

/// <summary>suppliers.json</summary>
public sealed class SupplierTable
{
    public required Supplier[] Suppliers { get; init; }
    /// <summary>What shops pay for a kind of goods compared with the price in the window. Big-ticket parts leave little profit, small accessories a lot, just like in real shops.</summary>
    public required Dictionary<string, double> Wholesale { get; init; }

    public Supplier Supplier(string id) => Array.Find(Suppliers, s => s.Id == id) ?? throw new KeyNotFoundException("Unknown supplier " + id);
}

/// <summary>market.json</summary>
public sealed class MarketTable
{
    public required NewsStory[] News { get; init; }
    public required NewsStory BigSale { get; init; }
    public required CompanyWish[] CompanyWishes { get; init; }
}

/// <summary>names.json: invented people, companies and places. Names are the same in every language.</summary>
public sealed class Names
{
    public required string[] Women { get; init; }
    public required string[] Men { get; init; }
    public required string[] Families { get; init; }
    public required string[] Companies { get; init; }
    public required string[] Streets { get; init; }
    public required string[] Towns { get; init; }
}
