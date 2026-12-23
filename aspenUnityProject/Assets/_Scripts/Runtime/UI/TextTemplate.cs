using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.UI
{
    /// <summary>
    /// Designer-authored text with named placeholders. Values are supplied by the caller
    /// each time the text is rendered, so the serialized template contains no runtime state.
    /// </summary>
    [Serializable, InlineProperty]
    public class TextTemplate
    {
        private static readonly char[] Braces = { '{', '}' };

        [SerializeField, TextArea(3, 8)] private string _text;

        public string Render(IReadOnlyDictionary<string, object> values = null)
        {
            return FormatText(_text, values);
        }

        public IEnumerable<string> GetValidationErrors(IReadOnlyDictionary<string, object> values)
        {
            var errors = new List<string>();
            FormatText(_text, values, errors);

            return errors;
        }

        private static string FormatText(string text, IReadOnlyDictionary<string, object> values,
            List<string> errors = null)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            var result = new StringBuilder();
            for (int index = 0; index < text.Length; index++)
            {
                char character = text[index];
                if (character != '{' && character != '}')
                {
                    result.Append(character);
                    continue;
                }

                // Double braces represent a literal brace.
                if (index + 1 < text.Length && text[index + 1] == character)
                {
                    result.Append(character);
                    index++;
                    continue;
                }

                // A placeholder must end at the next closing brace, with no nested braces.
                int end = -1;
                if (character == '{')
                    end = text.IndexOfAny(Braces, index + 1);

                if (end < 0 || text[end] != '}')
                {
                    if (errors != null)
                        errors.Add($"Unmatched brace in template text: {character}");

                    result.Append(character);
                    continue;
                }

                string token = text.Substring(index + 1, end - index - 1);
                if (TryResolveToken(token, values, out string formattedValue, out string error))
                {
                    result.Append(formattedValue);
                }
                else
                {
                    if (errors != null)
                        errors.Add(error);

                    // Keep invalid placeholders visible so authoring errors are easy to find.
                    result.Append(text, index, end - index + 1);
                }

                index = end;
            }

            return result.ToString();
        }

        private static bool TryResolveToken(string token, IReadOnlyDictionary<string, object> values,
            out string result, out string error)
        {
            result = string.Empty;
            error = null;

            // The first colon separates the value name from an optional numeric format.
            string name = token;
            string format = string.Empty;
            int separator = token.IndexOf(':');
            if (separator >= 0)
            {
                name = token.Substring(0, separator);
                format = token.Substring(separator + 1);
            }

            if (!IsValidName(name) || (separator >= 0 && format.Length == 0))
            {
                error = $"Invalid template placeholder '{{{token}}}'.";
                return false;
            }

            if (values == null || !values.TryGetValue(name, out object value))
            {
                error = $"Unknown template value '{name}'.";
                return false;
            }

            if (value is IFormattable formattable)
            {
                try
                {
                    result = formattable.ToString(format, CultureInfo.CurrentCulture);
                    return true;
                }
                catch (FormatException)
                {
                    error = $"Invalid format '{format}' for template value '{name}'.";
                    return false;
                }
            }

            if (!string.IsNullOrEmpty(format))
            {
                error = $"Template value '{name}' does not support numeric formatting.";
                return false;
            }

            if (value != null)
                result = value.ToString();

            return true;
        }

        private static bool IsValidName(string name)
        {
            if (string.IsNullOrEmpty(name) || (!char.IsLetter(name[0]) && name[0] != '_'))
                return false;

            foreach (char character in name)
            {
                if (!char.IsLetterOrDigit(character) && character != '_')
                    return false;
            }

            return true;
        }
    }

    public interface IHasTooltipValue
    {
        Dictionary<string, object> GetTooltipValues();
    }
}
