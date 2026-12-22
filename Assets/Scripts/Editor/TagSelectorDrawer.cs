using UnityEditor;
using UnityEngine;
using Unfinished.Data;

/// <summary>
/// 把标记了 [TagSelector] 的 string 字段绘制成 Tag 下拉菜单，
/// 选项与 GameObject Inspector 上的 Tag 选择器完全一致（含 Untagged 与 TagManager 中的自定义 Tag）。
/// </summary>
[CustomPropertyDrawer(typeof(TagSelectorAttribute))]
public class TagSelectorDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.String)
        {
            EditorGUI.LabelField(position, label.text, "TagSelector 只能用于 string 字段");
            return;
        }

        EditorGUI.BeginProperty(position, label, property);
        property.stringValue = EditorGUI.TagField(position, label, property.stringValue, EditorStyles.popup);
        EditorGUI.EndProperty();
    }
}
