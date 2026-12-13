using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace ChainRescue
{
    internal sealed class Review
    {
        public readonly Window Window;
        public readonly object[] Choices;
        private readonly Button confirm;

        public Review(MergeResult result, int versions, bool demo)
        {
            Window = (Window)XamlReader.Parse(MergeEngine.ReadResource("Review.xaml"));
            var heading = (TextBlock)Window.FindName("Heading");
            var details = (TextBlock)Window.FindName("Details");
            var cards = (StackPanel)Window.FindName("Cards");
            confirm = (Button)Window.FindName("Confirm");
            Choices = new object[result.conflicts.Length];
            heading.Text = (demo ? "示例 · " : "") + Choices.Length + " 处内容需要确认";
            details.Text = String.Format("共 {0} 份接龙，已去重 {1} 条。字母代表复制顺序。", versions, result.duplicates);
            for (int index = 0; index < Choices.Length; index++)
            {
                var row = result.conflicts[index];
                var panel = new StackPanel();
                panel.Children.Add(new TextBlock {
                    Text = row.name, FontWeight = FontWeights.Bold, FontSize = 16,
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6)
                });
                for (int i = 0; i < row.options.Length; i++)
                {
                    var entry = row.options[i];
                    AddChoice(panel, index, i, "版本 " + String.Join("、", entry.sources) + "     " + entry.text);
                }
                if (!row.isTitle) AddChoice(panel, index, "all", "分别保留");
                AddChoice(panel, index, "exclude", "移除该条");
                cards.Children.Add(new Border {
                    Background = Brushes.White, CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(18, 14, 18, 10), Margin = new Thickness(0, 0, 0, 10),
                    Child = panel
                });
            }
            confirm.Click += (sender, args) => Window.DialogResult = true;
        }

        private void AddChoice(Panel panel, int index, object value, string text)
        {
            var button = new RadioButton {
                Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }
            };
            button.Checked += (sender, args) => {
                Choices[index] = value;
                confirm.IsEnabled = Choices.All(choice => choice != null);
            };
            panel.Children.Add(button);
        }
    }
}
