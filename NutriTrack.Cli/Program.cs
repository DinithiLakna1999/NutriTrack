// TOP-LEVEL STATEMENTS: no Main method or class is written; the compiler generates
// them for us. Code runs from the first line down.

// `var` = implicit typing. The compiler infers the type from the value on the right.
// Here 0 is a whole number, so totalCalories is an `int` (32-bit integer).
// It is declared OUTSIDE the loop so it keeps its value between iterations (scope).
var totalCalories = 0;

// `while (true)` = infinite loop. We leave it ourselves with `break`.
while (true)
{
    // Console = a static class in the System namespace (implicit usings imports System).
    // WriteLine = a METHOD that prints text, then moves to a new line. (Write does not.)
    Console.WriteLine("Enter meal's name (or 'done' to finish):");

    // ReadLine = method that reads one line typed by the user, up to Enter.
    // It returns `string?`: the `?` means NULLABLE, so it can return null
    // (e.g. when input ends with Ctrl+Z). This is a nullable reference type.
    // This variable is declared INSIDE the loop, so its scope is one iteration.
    var mealName = Console.ReadLine();

    // string.Equals(a, b, comparison) compares two strings.
    // StringComparison.OrdinalIgnoreCase = compare character codes, ignoring upper/lower
    // case, so "DONE", "Done" and "done" all match. Safe even if mealName is null.
    if (string.Equals(mealName, "done", StringComparison.OrdinalIgnoreCase))
    {
        // `break` = leave the nearest loop immediately.
        // It runs BEFORE the calorie prompt, so "done" never asks for calories.
        break;
    }

    Console.WriteLine("Enter meal's calories:");
    var mealCalories = Console.ReadLine();

    // int.Parse = converts a string to an int. Throws a FormatException for text like "abc"
    // and an ArgumentNullException for null. Day 2: replace with int.TryParse.
    // `!` = null-forgiving operator: tells the compiler "I know this isn't null".
    // It only silences the warning; it does NOT check anything at runtime.
    // `+=` = compound assignment, same as: totalCalories = totalCalories + value
    totalCalories += int.Parse(mealCalories!);
}

// `$"..."` = STRING INTERPOLATION. Anything inside { } is evaluated and inserted
// into the text. Cleaner than "Total: " + totalCalories (concatenation).
Console.WriteLine($"Total calories today: {totalCalories}");
