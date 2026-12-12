// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace RBI
{
    public enum HAlign
    {
        Left,
        Center,
        Right,
    }

    /// <summary>
    /// A list in an inspector whose rows are spread over several parallel serialized arrays (one array per column).
    /// Subclasses name the main array, register the other arrays with AddSerializedArray, and draw each row.
    /// Adding and removing rows keeps every registered array the same length.
    ///
    /// Row drawing: call InitRect(ref rect) first, then each Draw... call moves down one line.
    /// </summary>
    public abstract class ReorderableListDisplay
    {
        public float indentUnit = 15;

        protected ReorderableList list;
        protected SerializedObject serializedObject;
        protected GUIContent header;
        protected List<SerializedProperty> properties = new List<SerializedProperty>();

        static readonly GUIContent labelAdd = new GUIContent("+");

        protected ReorderableListDisplay(SerializedObject serializedObject)
        {
            this.serializedObject = serializedObject;
            header = new GUIContent("List");

            list = new ReorderableList(serializedObject, mainListProperty(serializedObject))
            {
                drawHeaderCallback = OnDrawHeader,
                drawElementCallback = OnDrawElement,
                elementHeightCallback = OnElementHeight,
                onAddCallback = OnAdd,
                onRemoveCallback = OnRemove,
                draggable = false,
                footerHeight = -15,
            };
        }

        protected abstract SerializedProperty mainListProperty(SerializedObject serializedObject);
        protected abstract void OnDrawElement(Rect rect, int index, bool isActive, bool isFocused);
        protected abstract float OnElementHeight(int index);

        protected virtual void OnDrawHeader(Rect rect)
        {
            GUI.Label(rect, header);
        }

        /// <summary>Adds a row at the end of every registered array, with empty or zero values.</summary>
        protected virtual void OnAdd(ReorderableList list)
        {
            int row = list.serializedProperty.arraySize;
            foreach (SerializedProperty column in properties)
            {
                column.arraySize = row + 1;
                _ClearValue(column.GetArrayElementAtIndex(row));
            }
            if (!properties.Contains(list.serializedProperty))
            {
                list.serializedProperty.arraySize = row + 1;
                _ClearValue(list.serializedProperty.GetArrayElementAtIndex(row));
            }

            serializedObject.ApplyModifiedProperties();
            list.index = row;
        }

        /// <summary>Removes the selected row from every registered array.</summary>
        protected virtual void OnRemove(ReorderableList list)
        {
            int row = list.index;
            if (row < 0 || row >= list.count)
                return;

            foreach (SerializedProperty column in properties)
                _RemoveAt(column, row);
            if (!properties.Contains(list.serializedProperty))
                _RemoveAt(list.serializedProperty, row);

            serializedObject.ApplyModifiedProperties();
            list.index = Mathf.Min(row, list.serializedProperty.arraySize - 1);
        }

        static void _RemoveAt(SerializedProperty array, int row)
        {
            if (row >= array.arraySize)
                return;
            // Object slots need clearing first, or Unity only blanks them instead of removing them
            SerializedProperty item = array.GetArrayElementAtIndex(row);
            if (item.propertyType == SerializedPropertyType.ObjectReference)
                item.objectReferenceValue = null;
            array.DeleteArrayElementAtIndex(row);
        }

        static void _ClearValue(SerializedProperty prop)
        {
            switch (prop.propertyType)
            {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Enum: prop.intValue = 0; break;
                case SerializedPropertyType.Float: prop.floatValue = 0; break;
                case SerializedPropertyType.Boolean: prop.boolValue = false; break;
                case SerializedPropertyType.String: prop.stringValue = ""; break;
                case SerializedPropertyType.Vector2: prop.vector2Value = Vector2.zero; break;
                case SerializedPropertyType.Vector3: prop.vector3Value = Vector3.zero; break;
                case SerializedPropertyType.Vector4: prop.vector4Value = Vector4.zero; break;
                case SerializedPropertyType.Vector2Int: prop.vector2IntValue = Vector2Int.zero; break;
                case SerializedPropertyType.Vector3Int: prop.vector3IntValue = Vector3Int.zero; break;
                case SerializedPropertyType.ObjectReference: prop.objectReferenceValue = null; break;
            }
        }

        /// <summary>Registers an array that holds one column of the list. Returns it for convenience.</summary>
        protected SerializedProperty AddSerializedArray(SerializedProperty prop)
        {
            if (prop != null)
                properties.Add(prop);
            return prop;
        }

        public int Count
        {
            get { return list.count; }
        }

        public void Draw(int indentLevel)
        {
            Rect rect = GUILayoutUtility.GetRect(0, list.GetHeight() + 16, GUILayout.ExpandWidth(true));
            rect.x += indentLevel * indentUnit;
            rect.width -= indentLevel * indentUnit;
            list.DoList(rect);
        }

        // ---- Row layout ----

        /// <summary>Call once at the start of OnDrawElement.</summary>
        protected void InitRect(ref Rect rect)
        {
            rect.height = EditorGUIUtility.singleLineHeight;
            rect.y -= EditorGUIUtility.singleLineHeight;
        }

        /// <summary>Moves down one line and returns that line, indented.</summary>
        protected Rect Indent(ref Rect rect, int indentLevel)
        {
            rect.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            Rect line = rect;
            line.x += indentLevel * indentUnit;
            return line;
        }

        protected Rect DrawPrefix(Rect rect, int indentLevel, GUIContent label)
        {
            Rect field = EditorGUI.PrefixLabel(rect, label);
            field.x -= indentLevel * indentUnit;
            return field;
        }

        Rect _Field(ref Rect rect, int indentLevel, GUIContent label)
        {
            return DrawPrefix(Indent(ref rect, indentLevel), indentLevel, label);
        }

        static Rect _Half(Rect field)
        {
            field.width = (field.width - 18) / 2;
            return field;
        }

        protected bool DrawToggle(ref Rect rect, int indentLevel, GUIContent label, bool value)
        {
            return EditorGUI.Toggle(_Field(ref rect, indentLevel, label), value);
        }

        protected void DrawToggle(ref Rect rect, int indentLevel, GUIContent label, SerializedProperty prop)
        {
            prop.boolValue = DrawToggle(ref rect, indentLevel, label, prop.boolValue);
        }

        protected void DrawToggle2(ref Rect rect, int indentLevel, GUIContent label, GUIContent label1, SerializedProperty prop1, GUIContent label2, SerializedProperty prop2)
        {
            Rect field = _Field(ref rect, indentLevel, label);
            float half = field.width / 2;
            _InlineToggle(new Rect(field.x, field.y, half, field.height), label1, prop1);
            _InlineToggle(new Rect(field.x + half, field.y, half, field.height), label2, prop2);
        }

        static void _InlineToggle(Rect rect, GUIContent label, SerializedProperty prop)
        {
            prop.boolValue = EditorGUI.Toggle(new Rect(rect.x, rect.y, 18, rect.height), prop.boolValue);
            EditorGUI.LabelField(new Rect(rect.x + 20, rect.y, rect.width - 20, rect.height), label);
        }

        protected Vector2Int DrawSizeField(ref Rect rect, int indentLevel, GUIContent label, Vector2Int size)
        {
            Rect field = _Field(ref rect, indentLevel, label);
            const float gap = 5, cross = 8;
            float boxWidth = (field.width - cross - gap * 2) / 2;

            Rect box = new Rect(field.x, field.y, boxWidth, field.height);
            int width = EditorGUI.DelayedIntField(box, size.x);
            box.x += boxWidth + gap;
            box.width = cross;
            EditorGUI.LabelField(box, "x");
            box.x += cross + gap;
            box.width = boxWidth;
            int height = EditorGUI.DelayedIntField(box, size.y);
            return new Vector2Int(width, height);
        }

        protected float DrawFloatField(ref Rect rect, int indentLevel, GUIContent label, float value)
        {
            return EditorGUI.DelayedFloatField(_Half(_Field(ref rect, indentLevel, label)), value);
        }

        protected void DrawFloatField(ref Rect rect, int indentLevel, GUIContent label, SerializedProperty prop)
        {
            prop.floatValue = DrawFloatField(ref rect, indentLevel, label, prop.floatValue);
        }

        protected int DrawIntField(ref Rect rect, int indentLevel, GUIContent label, int value)
        {
            return EditorGUI.DelayedIntField(_Half(_Field(ref rect, indentLevel, label)), value);
        }

        protected void DrawIntField(ref Rect rect, int indentLevel, GUIContent label, SerializedProperty prop)
        {
            prop.intValue = DrawIntField(ref rect, indentLevel, label, prop.intValue);
        }

        protected T DrawEnumField<T>(ref Rect rect, int indentLevel, GUIContent label, T value) where T : Enum
        {
            return (T)EditorGUI.EnumPopup(_Half(_Field(ref rect, indentLevel, label)), value);
        }

        protected int DrawPopupField(ref Rect rect, int indentLevel, GUIContent label, int selected, string[] options)
        {
            Rect field = _Field(ref rect, indentLevel, label);
            if (options == null || options.Length == 0)
                return 0;
            return EditorGUI.Popup(field, Mathf.Clamp(selected, 0, options.Length - 1), options);
        }

        protected void DrawPopupField(ref Rect rect, int indentLevel, GUIContent label, SerializedProperty prop, string[] options)
        {
            prop.intValue = DrawPopupField(ref rect, indentLevel, label, prop.intValue, options);
        }

        protected void DrawPropertyField(ref Rect rect, int indentLevel, GUIContent label, SerializedProperty prop)
        {
            EditorGUI.PropertyField(_Field(ref rect, indentLevel, label), prop, GUIContent.none);
        }

        protected T DrawObjectField<T>(ref Rect rect, int indentLevel, GUIContent label, T obj, bool allowSceneObjects) where T : UnityEngine.Object
        {
            return (T)EditorGUI.ObjectField(_Field(ref rect, indentLevel, label), obj, typeof(T), allowSceneObjects);
        }

        protected void DrawObjectField(ref Rect rect, int indentLevel, GUIContent label, SerializedProperty prop)
        {
            EditorGUI.ObjectField(_Field(ref rect, indentLevel, label), prop, GUIContent.none);
        }

        protected bool DrawObjectFieldWithAdd(ref Rect rect, int indentLevel, GUIContent label, SerializedProperty prop)
        {
            return DrawObjectFieldWithAdd(ref rect, indentLevel, label, prop, labelAdd, EditorGUIUtility.singleLineHeight, GUI.backgroundColor);
        }

        protected bool DrawObjectFieldWithAdd(ref Rect rect, int indentLevel, GUIContent label, SerializedProperty prop, GUIContent addLabel, float addWidth)
        {
            return DrawObjectFieldWithAdd(ref rect, indentLevel, label, prop, addLabel, addWidth, GUI.backgroundColor);
        }

        protected bool DrawObjectFieldWithAdd(ref Rect rect, int indentLevel, GUIContent label, SerializedProperty prop, GUIContent addLabel, float addWidth, Color buttonColor)
        {
            Rect field = _Field(ref rect, indentLevel, label);
            Rect button = new Rect(field.xMax - addWidth, field.y, addWidth, field.height);
            field.width -= addWidth + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.ObjectField(field, prop, GUIContent.none);

            Color saved = GUI.backgroundColor;
            GUI.backgroundColor = buttonColor;
            bool pressed = GUI.Button(button, addLabel, EditorStyles.miniButton);
            GUI.backgroundColor = saved;
            return pressed;
        }

        protected bool DrawButton(ref Rect rect, int indentLevel, GUIContent label, HAlign align, float width)
        {
            Rect line = Indent(ref rect, indentLevel);
            if (align == HAlign.Right)
                line.x += line.width - width;
            else if (align == HAlign.Center)
                line.x += (line.width - width) / 2;
            line.width = width;
            return GUI.Button(line, label);
        }
    }
}
