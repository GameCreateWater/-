using UnityEditor;
using UnityEngine;

/// <summary>
/// EnemyChaserのTooltipを、マウスを重ねなくてもInspectorへ常時表示します。
/// 新しいTooltip付き変数を追加した場合も、自動的に同じ形式で説明が表示されます。
/// </summary>
[CustomEditor(typeof(EnemyChaser))]
[CanEditMultipleObjects]
public sealed class EnemyChaserEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;

            // Script欄は確認だけ可能にし、参照が誤って変更されないようにします。
            using (new EditorGUI.DisabledScope(property.propertyPath == "m_Script"))
                EditorGUILayout.PropertyField(property, true);

            // Tooltipが設定された項目では、その文章を項目の直下へ常時表示します。
            if (!string.IsNullOrWhiteSpace(property.tooltip))
                EditorGUILayout.HelpBox(property.tooltip, MessageType.Info);
        }

        serializedObject.ApplyModifiedProperties();
    }
}
