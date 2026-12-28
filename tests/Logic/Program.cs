using SeTalk.Core;

int checks = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    checks++;
}

Check(Passage.Clean(" \r\n\t\a\0 ") == "", "ignore blank selections");
Check(Passage.Clean("  hello\aworld! \r\n") == "hello world!", "strip control characters");
Check(!Passage.Split("").Any(), "empty input");
var phrase = new string('a', 1600) + ". ";
Check(Passage.Split(phrase + new string('b', 700) + " gap " + phrase).First() == phrase, "sentence boundary");
var edge = new string('a', Passage.ChunkSize - 1) + "🦋" + new string('z', 200);
Check(Passage.Split(edge).First().Length == Passage.ChunkSize - 1, "surrogate pair");

var random = new Random(871);
var words = new[] { "Hello ", "世界！ ", "a. ", "🌎", "line\r\n", "wörds", "தமிழ் ", " ", "😄", "x" };
for (int i = 0; i < 100; i++)
{
    string text = string.Concat(Enumerable.Range(0, random.Next(10000))
        .Select(_ => words[random.Next(words.Length)]));
    var chunks = Passage.Split(text).ToArray();
    Check(string.Concat(chunks) == text, "no lost text");
    Check(chunks.All(c => c.Length is > 0 and <= Passage.ChunkSize), "bounded requests");
    Check(chunks.All(c => !char.IsLowSurrogate(c[0]) && !char.IsHighSurrogate(c[^1])), "valid UTF-16");
}

Check(Placement.Near(600, 300, 170, 74, 0, 0, 1920, 1040, 10) == (515, 310), "below cursor");
Check(Placement.Near(1919, 1020, 170, 74, 0, 0, 1920, 1040, 10) == (1750, 936), "flip above taskbar");
Check(Placement.Near(-1920, -300, 340, 148, -1920, -400, 0, 680, 20) == (-1920, -280), "secondary monitor");
for (int i = 0; i < 1000; i++)
{
    int x = random.Next(-2500, 400), y = random.Next(-2000, 500);
    var pos = Placement.Near(x, y, 340, 148, -1920, -1080, 0, 0, 20);
    Check(pos.x >= -1920 && pos.x + 340 <= 0 && pos.y >= -1080 && pos.y + 148 <= 0, "work area");
}
Console.WriteLine($"{checks} checks passed.");
