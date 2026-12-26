namespace Dilcore.Analyzers.Tests;

internal static class Sources
{
    public const string TaskWithoutAsync = """
        using System.Threading.Tasks;
        public class Sample
        {
            public Task Load() => Task.CompletedTask;
        }
        """;

    public const string TaskWithAsync = """
        using System.Threading.Tasks;
        public class Sample
        {
            public Task LoadAsync() => Task.CompletedTask;
        }
        """;

    public const string MediatRHandle = """
        using System.Threading.Tasks;
        public class Sample
        {
            public Task Handle() => Task.CompletedTask;
        }
        """;

    public const string NestedIf = """
        public class Sample
        {
            public void Run(bool outer, bool inner)
            {
                if (outer)
                {
                    if (inner)
                    {
                        return;
                    }
                }
            }
        }
        """;

    public const string SingleIf = """
        public class Sample
        {
            public void Run(bool outer)
            {
                if (outer)
                {
                    return;
                }
            }
        }
        """;

    public const string IfElse = """
        public class Sample
        {
            public void Run(bool outer)
            {
                if (outer)
                {
                    return;
                }
                else
                {
                    return;
                }
            }
        }
        """;

    public const string TryCatch = """
        using System;
        public class Sample
        {
            public void Run()
            {
                try
                {
                    return;
                }
                catch (Exception)
                {
                    return;
                }
            }
        }
        """;

    public const string TwoTypes = """
        public class First
        {
        }

        public class Second
        {
        }
        """;

    public const string OneType = """
        public class First
        {
        }
        """;

    public const string LambdaProjection = """
        using System.Linq;
        public class Sample
        {
            public string[] Run(string[] values) => values.Select(value => value.Trim()).ToArray();
        }
        """;

    public const string LambdaMappingCall = """
        public class Sample
        {
            public int Run(int value) => Apply(value, item => Map(item));
            private static int Apply(int value, System.Func<int, int> map) => map(value);
            private static int Map(int value) => value + 1;
        }
        """;

    public const string LambdaMultiStatement = """
        public class Sample
        {
            public int Run(int value) => Apply(value, item =>
            {
                var next = item + 1;
                return next;
            });
            private static int Apply(int value, System.Func<int, int> map) => map(value);
        }
        """;

    public const string LambdaAssignment = """
        public class Sample
        {
            public void Run(Options options) => Configure(options, item => item.Name = "x");
            private static void Configure(Options options, System.Action<Options> configure) => configure(options);
        }

        public class Options
        {
            public string Name { get; set; }
        }
        """;

    public const string LambdaSimpleCondition = """
        using System.Linq;
        public class Sample
        {
            public bool Run(int[] values) => values.Any(value => value == 1);
        }
        """;

    public const string LambdaEqualsCondition = """
        using System;
        using System.Linq;
        public class Sample
        {
            public bool Run(Item[] values) => values.Any(item => item.Name.Equals("a", StringComparison.Ordinal));
        }

        public class Item
        {
            public string Name { get; set; }
        }
        """;

    public const string LambdaInvocationCondition = """
        using System.Linq;
        public class Sample
        {
            public bool Run(string[] values) => values.Any(value => !string.IsNullOrEmpty(value));
        }
        """;

    public const string LambdaCombinedCondition = """
        using System.Linq;
        public class Sample
        {
            public bool Run(Item[] values) => values.Any(item => item.IsActive && item.Id > 0);
        }

        public class Item
        {
            public bool IsActive { get; set; }
            public int Id { get; set; }
        }
        """;

    public const string LambdaNullCondition = """
        using System.Linq;
        public class Sample
        {
            public Item Run(Item[] values) => values.FirstOrDefault(item => item is not null);
        }

        public class Item
        {
        }
        """;

    public const string LambdaObjectInitializer = """
        using System.Linq;
        public class Sample
        {
            public Item[] Run(string[] values) => values.Select(value => new Item { Name = value }).ToArray();
        }

        public class Item
        {
            public string Name { get; set; }
        }
        """;

    public const string LambdaMultilineObjectInitializer = """
        using System.Linq;
        public class Sample
        {
            public Item[] Run(string[] values) => values.Select(value => new Item
            {
                Name = value,
                Length = value.Length
            }).ToArray();
        }

        public class Item
        {
            public string Name { get; set; }
            public int Length { get; set; }
        }
        """;

    public const string LambdaMultilineWithExpression = """
        using System.Linq;
        public class Sample
        {
            public Item[] Run(Item[] values) => values.Select(item => item with
            {
                Name = item.Name.Trim()
            }).ToArray();
        }

        public record Item
        {
            public string Name { get; init; }
        }
        """;

    public const string LambdaExpressionTree = """
        using System;
        using System.Linq.Expressions;
        public class Sample
        {
            public Expression<Func<Item, string>> Run() => item => item.Name;
        }

        public class Item
        {
            public string Name { get; set; }
        }
        """;

    public static string CreateLongMethod(int lineCount)
    {
        var bodyLines = lineCount - 3;
        var statements = string.Join("\n", Enumerable.Repeat("        var value = 1;", bodyLines));
        return "public class Sample\n{\n    public void Run()\n    {\n" + statements + "\n    }\n}\n";
    }
}
