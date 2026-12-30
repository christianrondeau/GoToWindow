using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace GoToWindow.Extensibility.ViewModel
{
	public class SearchHelper
	{
		public const int NoMatch = 0;
		public const int InsideWord = 1;
		public const int Initials = 2;
		public const int StartOfWord = 3;

		private const CompareOptions Options = CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreCase;

		public static bool IsShown(string searchQuery, params string[] fields)
		{
			return GetRank(searchQuery, fields) != NoMatch;
		}

		/// <summary>
		/// How well the fields match the query; the higher the better. All words must match, and the worst one decides.
		/// </summary>
		public static int GetRank(string searchQuery, params string[] fields)
		{
			var words = (searchQuery ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

			if (words.Length == 0)
				return StartOfWord;

			var text = string.Join(" ", fields);
			var initials = new Lazy<string>(() => string.Join(" ", fields.Select(GetInitials)));

			return words.Min(word => GetWordRank(text, initials, word));
		}

		private static int GetWordRank(string text, Lazy<string> initials, string word)
		{
			var compareInfo = CultureInfo.CurrentUICulture.CompareInfo;
			var index = compareInfo.IndexOf(text, word, Options);
			var found = index > -1;

			while (index > -1)
			{
				if (IsStartOfWord(text, index))
					return StartOfWord;

				index = index + 1 < text.Length ? compareInfo.IndexOf(text, word, index + 1, Options) : -1;
			}

			if (compareInfo.IndexOf(initials.Value, word, Options) > -1)
				return Initials;

			return found ? InsideWord : NoMatch;
		}

		private static string GetInitials(string text)
		{
			var initials = new StringBuilder();

			for (var i = 0; i < text?.Length; i++)
			{
				if (IsStartOfWord(text, i))
					initials.Append(text[i]);
			}

			return initials.ToString();
		}

		/// <summary>
		/// Also finds the words of names such as WindowsTerminal, VSCode or Python3
		/// </summary>
		private static bool IsStartOfWord(string text, int index)
		{
			var current = text[index];

			if (!char.IsLetterOrDigit(current))
				return false;

			if (index == 0)
				return true;

			var previous = text[index - 1];

			if (!char.IsLetterOrDigit(previous))
				return !IsApostropheInsideWord(text, index - 1);

			if (char.IsDigit(current))
				return !char.IsDigit(previous);

			if (!char.IsUpper(current))
				return false;

			return !char.IsUpper(previous) || index + 1 < text.Length && char.IsLower(text[index + 1]);
		}

		private static bool IsApostropheInsideWord(string text, int index)
		{
			// "User's", but not "L'application"
			return text[index] is '\'' or '’'
				&& index > 0 && char.IsLetterOrDigit(text[index - 1])
				&& (index + 2 >= text.Length || !char.IsLetterOrDigit(text[index + 2]));
		}
	}
}
