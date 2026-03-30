using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;

interface INameAndCopy
{
    string Name { get; set; }
    object DeepCopy();
}

enum TimeFrame { Year, TwoYears, Long }

class Person : INameAndCopy
{
    private string firstName;
    private string lastName;
    private DateTime birthDate;

    public Person(string firstName, string lastName, DateTime birthDate)
    {
        FirstName = firstName;
        LastName = lastName;
        BirthDate = birthDate;
    }

    public Person() : this("Unknown", "Unknown", new DateTime(2000, 1, 1)) { }

    public string Name
    {
        get => $"{firstName} {lastName}";
        set
        {
            string[] parts = value.Split(' ');
            firstName = parts.Length > 0 ? parts[0] : "";
            lastName = parts.Length > 1 ? parts[1] : "";
        }
    }

    public string FirstName { get => firstName; init => firstName = value; }
    public string LastName { get => lastName; init => lastName = value; }
    public DateTime BirthDate { get => birthDate; init => birthDate = value; }

    public int BirthYear
    {
        get => birthDate.Year;
        set => birthDate = new DateTime(value, birthDate.Month, birthDate.Day);
    }

    public override bool Equals(object? obj)
    {
        if (obj is not Person other) return false;
        return firstName == other.firstName &&
               lastName == other.lastName &&
               birthDate == other.birthDate;
    }

    public static bool operator ==(Person? a, Person? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        return a.Equals(b);
    }

    public static bool operator !=(Person? a, Person? b) => !(a == b);

    public override int GetHashCode() => HashCode.Combine(firstName, lastName, birthDate);

    public override string ToString() => $"Person({firstName} {lastName}, {birthDate:dd.MM.yyyy})";

    public virtual string ToShortString() => $"{lastName} {firstName}";

    public virtual object DeepCopy() => new Person(firstName, lastName, birthDate);
}

class Paper
{
    public string Title { get; set; }
    public Person Author { get; set; }
    public DateTime PublicationDate { get; set; }

    public Paper(string title, Person author, DateTime publicationDate)
    {
        Title = title;
        Author = author;
        PublicationDate = publicationDate;
    }

    public Paper() : this("No Title", new Person(), DateTime.Now) { }

    public virtual object DeepCopy() =>
        new Paper(Title, (Person)Author.DeepCopy(), PublicationDate);

    public override string ToString() =>
        $"Paper(\"{Title}\", {Author.ToShortString()}, {PublicationDate:dd.MM.yyyy})";
}

class Team : INameAndCopy, IComparable, IComparable<Team>
{
    protected string organization;
    protected int registrationNumber;

    public Team(string organization, int registrationNumber)
    {
        if (registrationNumber <= 0)
            throw new ArgumentException($"RegistrationNumber must be > 0, got: {registrationNumber}");
        Organization = organization;
        RegistrationNumber = registrationNumber;
    }

    public Team() : this("Default Org", 1) { }

    public string Name
    {
        get => organization;
        set => organization = value;
    }

    public string Organization
    {
        get => organization;
        set => organization = value;
    }

    public int RegistrationNumber
    {
        get => registrationNumber;
        init
        {
            if (value <= 0)
                throw new ArgumentException($"RegistrationNumber must be > 0, got: {value}");
            registrationNumber = value;
        }
    }

    public int CompareTo(object? obj)
    {
        if (obj is not Team other)
            throw new ArgumentException("Object is not a Team");
        return registrationNumber.CompareTo(other.registrationNumber);
    }

    public int CompareTo(Team? other)
    {
        if (other == null) return 1;
        return registrationNumber.CompareTo(other.registrationNumber);
    }

    public override bool Equals(object? obj)
    {
        if (obj is not Team other) return false;
        return organization == other.organization &&
               registrationNumber == other.registrationNumber;
    }

    public static bool operator ==(Team? a, Team? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        return a.Equals(b);
    }

    public static bool operator !=(Team? a, Team? b) => !(a == b);

    public override int GetHashCode() => HashCode.Combine(organization, registrationNumber);

    public virtual object DeepCopy() => new Team(organization, registrationNumber);

    public override string ToString() =>
        $"Team(org=\"{organization}\", regNum={registrationNumber})";
}

class ResearchTeamEnumerator : IEnumerator
{
    private readonly List<Person> members;
    private readonly List<Paper> papers;
    private int index = -1;
    private readonly List<Person> withPapers;

    public ResearchTeamEnumerator(List<Person> members, List<Paper> papers)
    {
        this.members = members;
        this.papers = papers;
        withPapers = new List<Person>();
        foreach (Person p in members)
            foreach (Paper paper in papers)
                if (paper.Author.Equals(p)) { withPapers.Add(p); break; }
    }

    public object Current
    {
        get
        {
            if (index < 0 || index >= withPapers.Count)
                throw new InvalidOperationException();
            return withPapers[index];
        }
    }

    public bool MoveNext() { index++; return index < withPapers.Count; }
    public void Reset() => index = -1;
}

class ResearchTeam : Team, INameAndCopy, IEnumerable, IComparer<ResearchTeam>
{
    private string topic;
    private TimeFrame duration;
    private List<Person> members;
    private List<Paper> papers;

    public ResearchTeam(string topic, string organization, int registrationNumber, TimeFrame duration)
        : base(organization, registrationNumber)
    {
        Topic = topic;
        Duration = duration;
        Members = new List<Person>();
        Papers = new List<Paper>();
    }

    public ResearchTeam() : this("Default Topic", "Default Org", 1, TimeFrame.Year) { }

    public new string Name
    {
        get => topic;
        set => topic = value;
    }

    string INameAndCopy.Name
    {
        get => topic;
        set => topic = value;
    }

    public string Topic { get => topic; set => topic = value; }
    public TimeFrame Duration { get => duration; set => duration = value; }
    public List<Paper> Papers { get => papers; set => papers = value; }
    public List<Person> Members { get => members; set => members = value; }

    public Team TeamData
    {
        get => new Team(organization, registrationNumber);
        init
        {
            organization = value.Organization;
            int regNum = value.RegistrationNumber;
            if (regNum <= 0)
                throw new ArgumentException($"RegistrationNumber must be > 0, got: {regNum}");
            registrationNumber = regNum;
        }
    }

    public Paper? LastPaper =>
        papers.Count == 0 ? null : papers[papers.Count - 1];

    public void AddPapers(params Paper[]? newPapers)
    {
        if (newPapers == null) return;
        foreach (var p in newPapers) papers.Add(p);
    }

    public void AddMembers(params Person[]? persons)
    {
        if (persons == null) return;
        foreach (var p in persons) members.Add(p);
    }

    public bool this[TimeFrame tf] => duration == tf;

    public int Compare(ResearchTeam? x, ResearchTeam? y)
    {
        if (x == null && y == null) return 0;
        if (x == null) return -1;
        if (y == null) return 1;
        return string.Compare(x.topic, y.topic, StringComparison.Ordinal);
    }

    public override object DeepCopy()
    {
        ResearchTeam copy = new ResearchTeam(topic, organization, registrationNumber, duration);
        foreach (Paper p in papers) copy.papers.Add((Paper)p.DeepCopy());
        foreach (Person m in members) copy.members.Add((Person)m.DeepCopy());
        return copy;
    }

    public override string ToString()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"ResearchTeam: topic=\"{topic}\", org=\"{organization}\", regNum={registrationNumber}, duration={duration}");
        sb.AppendLine("  Members:");
        foreach (Person m in members) sb.AppendLine($"    {m}");
        sb.AppendLine("  Papers:");
        foreach (Paper p in papers) sb.AppendLine($"    {p}");
        return sb.ToString();
    }

    public string ToShortString() =>
        $"ResearchTeam: topic=\"{topic}\", org=\"{organization}\", regNum={registrationNumber}, duration={duration}, members={members.Count}, papers={papers.Count}";

    public IEnumerable GetMembersWithoutPapers()
    {
        foreach (Person m in members)
        {
            bool hasPaper = false;
            foreach (Paper p in papers)
                if (p.Author.Equals(m)) { hasPaper = true; break; }
            if (!hasPaper) yield return m;
        }
    }

    public IEnumerable GetPapersLastNYears(int n)
    {
        DateTime threshold = DateTime.Now.AddYears(-n);
        foreach (Paper p in papers)
            if (p.PublicationDate >= threshold)
                yield return p;
    }

    public IEnumerator GetEnumerator() =>
        new ResearchTeamEnumerator(members, papers);

    public IEnumerable GetMembersWithMultiplePapers()
    {
        foreach (Person m in members)
        {
            int count = 0;
            foreach (Paper p in papers)
                if (p.Author.Equals(m)) count++;
            if (count > 1) yield return m;
        }
    }

    public IEnumerable GetPapersLastYear()
    {
        DateTime threshold = DateTime.Now.AddYears(-1);
        foreach (Paper p in papers)
            if (p.PublicationDate >= threshold)
                yield return p;
    }
}

class ResearchTeamComparerByPapersCount : IComparer<ResearchTeam>
{
    public int Compare(ResearchTeam? x, ResearchTeam? y)
    {
        if (x == null && y == null) return 0;
        if (x == null) return -1;
        if (y == null) return 1;
        return x.Papers.Count.CompareTo(y.Papers.Count);
    }
}

class ResearchTeamCollection
{
    private List<ResearchTeam> list = new List<ResearchTeam>();

    public void AddDefaults()
    {
        var p1 = new Person("Ivan", "Shevchenko", new DateTime(1985, 3, 10));
        var p2 = new Person("Olena", "Kovalenko", new DateTime(1990, 7, 22));
        var p3 = new Person("Mykola", "Bondarenko", new DateTime(1992, 5, 5));

        var rt1 = new ResearchTeam("AI Research", "University A", 10, TimeFrame.Year);
        rt1.AddMembers(p1, p2);
        rt1.AddPapers(new Paper("ML Basics", p1, new DateTime(2023, 1, 1)));

        var rt2 = new ResearchTeam("Blockchain Study", "University B", 5, TimeFrame.TwoYears);
        rt2.AddMembers(p2, p3);
        rt2.AddPapers(
            new Paper("DeFi Overview", p2, new DateTime(2024, 3, 1)),
            new Paper("Smart Contracts", p3, new DateTime(2025, 6, 1)));

        var rt3 = new ResearchTeam("Quantum Computing", "University C", 20, TimeFrame.Long);
        rt3.AddMembers(p1, p2, p3);
        rt3.AddPapers(
            new Paper("Qubits", p1, new DateTime(2022, 5, 1)),
            new Paper("Entangling", p2, new DateTime(2023, 9, 1)),
            new Paper("Error Cor.", p3, new DateTime(2026, 1, 10)));

        list.Add(rt1);
        list.Add(rt2);
        list.Add(rt3);
    }

    public void AddResearchTeams(params ResearchTeam[] teams)
    {
        foreach (var t in teams) list.Add(t);
    }

    public void SortByRegistrationNumber() => list.Sort();
    public void SortByTopic() => list.Sort(new ResearchTeam());
    public void SortByPapersCount() => list.Sort(new ResearchTeamComparerByPapersCount());

    public int MinRegistrationNumber =>
        list.Count == 0 ? 0 : list.Min(rt => rt.RegistrationNumber);

    public IEnumerable<ResearchTeam> TwoYearsProjects =>
        list.Where(rt => rt.Duration == TimeFrame.TwoYears);

    public List<ResearchTeam> NGroup(int value) =>
        list.GroupBy(rt => rt.Members.Count)
            .Where(g => g.Key == value)
            .SelectMany(g => g)
            .ToList();

    public override string ToString()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== ResearchTeamCollection (full) ===");
        foreach (var rt in list) sb.AppendLine(rt.ToString());
        return sb.ToString();
    }

    public virtual string ToShortList()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== ResearchTeamCollection (short) ===");
        foreach (var rt in list) sb.AppendLine(rt.ToShortString());
        return sb.ToString();
    }
}

class TestCollections
{
    private List<Team> listTeam;
    private List<string> listString;
    private Dictionary<Team, ResearchTeam> dictTeamRT;
    private Dictionary<string, ResearchTeam> dictStringRT;

    private ImmutableList<Team> immListTeam;
    private ImmutableList<string> immListString;
    private ImmutableDictionary<Team, ResearchTeam> immDictTeamRT;
    private ImmutableDictionary<string, ResearchTeam> immDictStringRT;

    private SortedList<Team, ResearchTeam> sortedListTeamRT;
    private SortedList<string, ResearchTeam> sortedListStringRT;
    private SortedDictionary<Team, ResearchTeam> sortedDictTeamRT;
    private SortedDictionary<string, ResearchTeam> sortedDictStringRT;

    public static ResearchTeam GenerateElement(int n)
    {
        var rt = new ResearchTeam($"Topic_{n}", $"Org_{n}", n + 1, (TimeFrame)(n % 3));
        rt.AddMembers(new Person($"FirstName_{n}", $"LastName_{n}",
            new DateTime(1980 + n % 40, (n % 12) + 1, (n % 28) + 1)));
        rt.AddPapers(new Paper($"Paper_{n}",
            new Person($"FirstName_{n}", $"LastName_{n}",
                new DateTime(1980 + n % 40, (n % 12) + 1, (n % 28) + 1)),
            new DateTime(2020 + n % 6, (n % 12) + 1, 1)));
        return rt;
    }

    public TestCollections(int count)
    {
        listTeam = new List<Team>();
        listString = new List<string>();
        dictTeamRT = new Dictionary<Team, ResearchTeam>();
        dictStringRT = new Dictionary<string, ResearchTeam>();

        sortedListTeamRT = new SortedList<Team, ResearchTeam>();
        sortedListStringRT = new SortedList<string, ResearchTeam>();
        sortedDictTeamRT = new SortedDictionary<Team, ResearchTeam>();
        sortedDictStringRT = new SortedDictionary<string, ResearchTeam>();

        for (int i = 0; i < count; i++)
        {
            ResearchTeam rt = GenerateElement(i);
            Team team = rt.TeamData;
            string str = team.ToString();

            listTeam.Add(team);
            listString.Add(str);
            dictTeamRT[team] = rt;
            dictStringRT[str] = rt;

            sortedListTeamRT[team] = rt;
            sortedListStringRT[str] = rt;
            sortedDictTeamRT[team] = rt;
            sortedDictStringRT[str] = rt;
        }

        immListTeam = ImmutableList.CreateRange(listTeam);
        immListString = ImmutableList.CreateRange(listString);
        immDictTeamRT = ImmutableDictionary.CreateRange(dictTeamRT);
        immDictStringRT = ImmutableDictionary.CreateRange(dictStringRT);
    }

    private static void Measure(string label, Action action, int repeats = 10000)
    {
        int tick1 = Environment.TickCount;
        for (int r = 0; r < repeats; r++) action();
        int tick2 = Environment.TickCount;
        Console.WriteLine($"  {label,-43} {tick2 - tick1,10}");
    }

    public void MeasureSearch(int n, string label)
    {
        ResearchTeam rt = GenerateElement(n);
        Team team = rt.TeamData;
        string str = team.ToString();

        Console.WriteLine($"\n--- Search: {label} ---");
        Console.WriteLine($"{"Collection",-45} {"Time (ms)",10}");
        Console.WriteLine(new string('-', 57));

        Measure("[Standard]  List<Team>.Contains", () => listTeam.Contains(team));
        Measure("[Standard]  List<string>.Contains", () => listString.Contains(str));
        Measure("[Standard]  Dictionary<Team>.ContainsKey", () => dictTeamRT.ContainsKey(team));
        Measure("[Standard]  Dictionary<string>.ContainsKey", () => dictStringRT.ContainsKey(str));
        Measure("[Standard]  Dictionary<Team>.ContainsValue", () => dictTeamRT.ContainsValue(rt));

        Console.WriteLine();

        Measure("[Immutable] ImmutableList<Team>.Contains", () => immListTeam.Contains(team));
        Measure("[Immutable] ImmutableList<string>.Contains", () => immListString.Contains(str));
        Measure("[Immutable] ImmutableDict<Team>.ContainsKey", () => immDictTeamRT.ContainsKey(team));
        Measure("[Immutable] ImmutableDict<string>.ContainsKey", () => immDictStringRT.ContainsKey(str));
        Measure("[Immutable] ImmutableDict<Team>.ContainsValue", () => immDictTeamRT.ContainsValue(rt));

        Console.WriteLine();

        Measure("[Sorted]    SortedList<Team>.ContainsKey", () => sortedListTeamRT.ContainsKey(team));
        Measure("[Sorted]    SortedList<string>.ContainsKey", () => sortedListStringRT.ContainsKey(str));
        Measure("[Sorted]    SortedList<Team>.ContainsValue", () => sortedListTeamRT.ContainsValue(rt));
        Measure("[Sorted]    SortedDict<Team>.ContainsKey", () => sortedDictTeamRT.ContainsKey(team));
        Measure("[Sorted]    SortedDict<string>.ContainsKey", () => sortedDictStringRT.ContainsKey(str));
        Measure("[Sorted]    SortedDict<Team>.ContainsValue", () => sortedDictTeamRT.ContainsValue(rt));
    }
}

class Program
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        Console.WriteLine("=== 1. Team: Equals, ReferenceEquals, GetHashCode ===");
        Team t1 = new Team("Science Lab", 101);
        Team t2 = new Team("Science Lab", 101);
        Console.WriteLine($"ReferenceEquals(t1, t2) = {ReferenceEquals(t1, t2)}");
        Console.WriteLine($"t1 == t2               = {t1 == t2}");
        Console.WriteLine($"t1.GetHashCode()        = {t1.GetHashCode()}");
        Console.WriteLine($"t2.GetHashCode()        = {t2.GetHashCode()}");
        Console.WriteLine();

        Console.WriteLine("=== 2. try/catch: invalid RegistrationNumber ===");
        try { Team bad = new Team() { RegistrationNumber = -5 }; }
        catch (ArgumentException ex) { Console.WriteLine($"Exception: {ex.Message}"); }
        Console.WriteLine();

        Console.WriteLine("=== 3. ResearchTeam data ===");
        Person p1 = new Person("Ivan", "Shevchenko", new DateTime(1985, 3, 10));
        Person p2 = new Person("Olena", "Kovalenko", new DateTime(1990, 7, 22));
        Person p3 = new Person("Mykola", "Bondarenko", new DateTime(1992, 5, 5));
        Person p4 = new Person("Anna", "Lysenko", new DateTime(1988, 11, 30));

        Paper paper1 = new Paper("ML Basics", p1, new DateTime(2022, 5, 1));
        Paper paper2 = new Paper("Deep Learning", p2, new DateTime(2023, 11, 15));
        Paper paper3 = new Paper("Neural Networks", p1, new DateTime(2024, 1, 20));
        Paper paper4 = new Paper("Data Science 2025", p3, new DateTime(2025, 3, 10));
        Paper paper5 = new Paper("AI Trends 2026", p2, new DateTime(2026, 1, 5));

        ResearchTeam rt = new ResearchTeam("AI Research", "University of Science", 42, TimeFrame.TwoYears);
        rt.AddMembers(p1, p2, p3, p4);
        rt.AddPapers(paper1, paper2, paper3, paper4, paper5);
        Console.WriteLine(rt.ToString());

        Console.WriteLine("=== 4. TeamData ===");
        Console.WriteLine($"TeamData: {rt.TeamData}");
        Console.WriteLine();

        Console.WriteLine("=== 5. DeepCopy ===");
        ResearchTeam rtCopy = (ResearchTeam)rt.DeepCopy();
        rt.Topic = "CHANGED TOPIC";
        rt.AddPapers(new Paper("New Paper", p1, DateTime.Now));
        Console.WriteLine($"Original: {rt.ToShortString()}, papers={rt.Papers.Count}");
        Console.WriteLine($"Copy:     {rtCopy.ToShortString()}, papers={rtCopy.Papers.Count}");
        rt.Topic = "AI Research";
        Console.WriteLine();

        Console.WriteLine("=== 6. Members WITHOUT publications ===");
        foreach (Person m in rt.GetMembersWithoutPapers()) Console.WriteLine($"  {m}");
        Console.WriteLine();

        Console.WriteLine("=== 7. Papers last 2 years ===");
        foreach (Paper p in rt.GetPapersLastNYears(2)) Console.WriteLine($"  {p}");
        Console.WriteLine();

        Console.WriteLine("=== 8. Members WITH publications (foreach on rt) ===");
        foreach (Person m in rt) Console.WriteLine($"  {m}");
        Console.WriteLine();

        Console.WriteLine("=== 9. Members with MORE THAN ONE publication ===");
        foreach (Person m in rt.GetMembersWithMultiplePapers()) Console.WriteLine($"  {m}");
        Console.WriteLine();

        Console.WriteLine("=== 10. Papers from last 1 year ===");
        foreach (Paper p in rt.GetPapersLastYear()) Console.WriteLine($"  {p}");
        Console.WriteLine();

        Console.WriteLine("=== 11. ResearchTeamCollection ===");
        ResearchTeamCollection col = new ResearchTeamCollection();
        col.AddDefaults();
        Console.WriteLine(col.ToString());

        Console.WriteLine("=== 12. Sort by RegistrationNumber (IComparable) ===");
        col.SortByRegistrationNumber();
        Console.WriteLine(col.ToShortList());

        Console.WriteLine("=== 13. Sort by Topic (IComparer in ResearchTeam) ===");
        col.SortByTopic();
        Console.WriteLine(col.ToShortList());

        Console.WriteLine("=== 14. Sort by PapersCount (IComparer in helper class) ===");
        col.SortByPapersCount();
        Console.WriteLine(col.ToShortList());

        Console.WriteLine("=== 15. MinRegistrationNumber ===");
        Console.WriteLine($"  Min regNum = {col.MinRegistrationNumber}");
        Console.WriteLine();

        Console.WriteLine("=== 16. TwoYears projects ===");
        foreach (var item in col.TwoYearsProjects)
            Console.WriteLine($"  {item.ToShortString()}");
        Console.WriteLine();

        Console.WriteLine("=== 17. NGroup(2) ===");
        var group = col.NGroup(2);
        if (group.Count == 0) Console.WriteLine("  (no teams with exactly 2 members)");
        foreach (var item in group) Console.WriteLine($"  {item.ToShortString()}");
        Console.WriteLine();

        Console.WriteLine("=== 18. TestCollections — Standard vs Immutable vs Sorted ===");
        Console.Write("Enter number of elements (e.g. 1000): ");
        int count = 1000;
        while (true)
        {
            string line = Console.ReadLine() ?? "";
            if (int.TryParse(line, out int parsed) && parsed > 0) { count = parsed; break; }
            Console.Write("Invalid input, try again: ");
        }

        TestCollections tc = new TestCollections(count);
        tc.MeasureSearch(0, $"first element (index 0)");
        tc.MeasureSearch(count / 2, $"middle element (index {count / 2})");
        tc.MeasureSearch(count - 1, $"last element (index {count - 1})");
        tc.MeasureSearch(count + 9999, $"NOT in collection (index {count + 9999})");
        Console.WriteLine();
    }
}
