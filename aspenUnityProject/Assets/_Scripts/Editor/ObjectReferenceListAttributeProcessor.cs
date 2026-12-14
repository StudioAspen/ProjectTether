using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Utilities;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;

namespace _Scripts.Editor
{
    public sealed class ObjectReferenceListAttributeProcessor<TReference> : OdinAttributeProcessor<List<TReference>>
        where TReference : class, new()
    {
        public override bool CanProcessSelfAttributes(InspectorProperty property)
        {
            for (Type type = typeof(TReference); type != null; type = type.BaseType)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ObjectReference<,>))
                    return true;
            }

            return false;
        }

        public override void ProcessSelfAttributes(InspectorProperty property, List<Attribute> attributes)
        {
            var settings = attributes.OfType<ListDrawerSettingsAttribute>().FirstOrDefault();
            if (settings == null)
            {
                settings = new ListDrawerSettingsAttribute();
                attributes.Add(settings);
            }

            if (string.IsNullOrEmpty(settings.CustomAddFunction))
                settings.CustomAddFunction = $"@new {GetTypeName(typeof(TReference))}()";
        }

        private static string GetTypeName(Type type)
        {
            if (!type.IsGenericType)
                return type.FullName.Replace('+', '.');

            string name = type.GetGenericTypeDefinition().FullName.Split('`')[0];
            string arguments = string.Join(", ", type.GetGenericArguments().Select(GetTypeName));
            return $"{name.Replace('+', '.')}<{arguments}>";
        }
    }
}
