using System;
using System.Windows.Controls;
using ChainRescue;

internal static class WindowsTests
{
    static void Require(bool ok, string test)
    {
        if (!ok) throw new Exception("Failed: " + test);
        Console.WriteLine("PASS " + test);
    }

    [STAThread]
    static int Main()
    {
        try
        {
            DateTime start = DateTime.UtcNow;
            var batch = new Batch();
            const string a = "#接龙\r\n周六\r\n1. 小鱼 +1\r\n2. 可乐";
            const string b = "#接龙\n周六\n1. 小鱼 +1\n2. 林夏";
            Require(!batch.Add("今天见", start) && !batch.Add("1. 单独一行", start), "ignore unrelated text");
            Require(batch.Add(a, start) && !batch.Add(a, start), "ignore duplicate copies");
            Require(batch.Add(b, start.AddSeconds(90)), "accept next branch");
            var result = MergeEngine.Run(batch.Snapshot());
            Require(result.conflicts.Length == 0 && result.text == "#接龙\n周六\n1. 小鱼 +1\n2. 可乐\n3. 林夏",
                "automatic merge through native JS engine");
            Require(!batch.Expire(start.AddSeconds(119)) && batch.Expire(start.AddSeconds(120)) && batch.Count == 0,
                "two-minute expiry from first copy");
            Require(batch.Add(a + "\n\n" + b, start) && batch.Count == 2, "two marked lists in one copy");
            batch.Clear();
            Require(batch.Add("1、甲\n2、乙", start) && batch.Add("1、甲\n2、丙", start), "plain numbered lists");
            string[] lists = { a, b.Replace("+1", "+2") };
            result = MergeEngine.Run(lists);
            Require(result.conflicts.Length == 1 && result.text == "", "ambiguity blocks clipboard output");
            var review = new Review(result, lists.Length, false);
            var confirm = (Button)review.Window.FindName("Confirm");
            var cards = (StackPanel)review.Window.FindName("Cards");
            var options = (StackPanel)((Border)cards.Children[0]).Child;
            Require(!confirm.IsEnabled, "confirm disabled at first");
            ((RadioButton)options.Children[2]).IsChecked = true;
            var resolved = MergeEngine.Run(lists, review.Choices);
            Require(confirm.IsEnabled && resolved.count == 3 && resolved.text.Contains("小鱼 +2"), "select second branch");
            ((RadioButton)options.Children[3]).IsChecked = true;
            Require(MergeEngine.Run(lists, review.Choices).count == 4, "keep both");
            ((RadioButton)options.Children[4]).IsChecked = true;
            Require(MergeEngine.Run(lists, review.Choices).count == 2, "remove entry");
            review.Window.Close();
            string name = "引号\"、反斜线\\、🏸";
            Require(MergeEngine.Run(new[] { "1. " + name, "1. " + name }).text == "1. " + name, "literal Unicode data");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}
