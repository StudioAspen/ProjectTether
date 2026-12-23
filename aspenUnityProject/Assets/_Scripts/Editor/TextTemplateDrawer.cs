using System.Linq;
using _Scripts.Runtime.UI;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace _Scripts.Editor
{
    [DrawerPriority(1)]
    public class TextTemplateDrawer : OdinValueDrawer<TextTemplate>
    {
        private GUIStyle _previewStyle;
        private bool _showFormattingExamples;

        protected override void DrawPropertyLayout(GUIContent label)
        {
            CallNextDrawer(label);

            if (ValueEntry.SmartValue == null || ValueEntry.ValueCount != 1)
                return;

            DrawFormattingExamples();

            if (Property.ParentValues[0] is not IHasTooltipValue provider)
                return;

            var values = provider.GetTooltipValues();
            TextTemplate template = ValueEntry.SmartValue;
            string availableValues = string.Join(", ", values.Keys.Select(key => $"{{{key}}}"));
            string guidance = $"Available values: {availableValues}\nUse {{value}} or {{value:0.##%}} to format a number.";
            EditorGUILayout.HelpBox(guidance, MessageType.Info);

            foreach (string error in template.GetValidationErrors(values).Distinct())
                EditorGUILayout.HelpBox(error, MessageType.Warning);

            string preview = template.Render(values);
            if (!string.IsNullOrWhiteSpace(preview))
            {
                if (_previewStyle == null)
                    _previewStyle = new GUIStyle(EditorStyles.helpBox) { richText = true, wordWrap = true };
                EditorGUILayout.LabelField("Preview", EditorStyles.miniBoldLabel);
                GUILayout.Label(preview, _previewStyle);
            }
        }

        private void DrawFormattingExamples()
        {
            _showFormattingExamples = EditorGUILayout.Foldout(_showFormattingExamples, "Formatting Examples", true);
            if (!_showFormattingExamples)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.LabelField("Placeholder", "Value → Output", EditorStyles.miniBoldLabel);
                EditorGUILayout.LabelField("{stacks}", "3 → 3");
                EditorGUILayout.LabelField("{damage:0.00}", $"25.5 → {25.5f:0.00}");
                EditorGUILayout.LabelField("{damage:N0}", $"1250 → {1250:N0}");
                EditorGUILayout.LabelField("{bonus:+0;-0;0}", $"15 → {15:+0;-0;0}");
                EditorGUILayout.LabelField("{chance:0.##%}", $"0.075 → {0.075f:0.##%}");
                EditorGUILayout.LabelField("{chance:P0}", $"0.15 → {0.15f:P0}");
                EditorGUILayout.HelpBox("Any C# format supported by the value's type can be used after the colon.", MessageType.None);
            }
        }
    }
}
