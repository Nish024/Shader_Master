using System;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

public class CustomLightingGUI : ShaderGUI
{
    private enum Expandable
    {
        SurfaceInputs = 1,
        SpecularInputs = 2,
    }

    private enum SpecularModels
    {
        None = 0,
        BPhong = 1,
        Ashikhmin = 2,
        GGX = 3,
    }

    private class Styles
    {
        public static readonly string[] SpecularModelsNames = Enum.GetNames(typeof(SpecularModels));
        public static readonly GUIContent SurfaceInputs = EditorGUIUtility.TrTextContent("Surface Inputs");
        public static readonly GUIContent SpecularInputs = EditorGUIUtility.TrTextContent("Specular Inputs");
        public static readonly GUIContent BaseMap = EditorGUIUtility.TrTextContent("Albedo Map");
        public static readonly GUIContent MatcapMap = EditorGUIUtility.TrTextContent("Matcap Map");
        public static readonly GUIContent LightInfluence = EditorGUIUtility.TrTextContent("Light Influence");
        public static readonly GUIContent SpecularModel = EditorGUIUtility.TrTextContent("Specular Model");

        public static readonly GUIContent PhongColor = EditorGUIUtility.TrTextContent("Color");
        public static readonly GUIContent PhongReflectionFactor = EditorGUIUtility.TrTextContent("Specular Factor");
        public static readonly GUIContent PhongRoughness = EditorGUIUtility.TrTextContent("Roughness");

        public static readonly GUIContent AshikhminColor = EditorGUIUtility.TrTextContent("Color");
        public static readonly GUIContent AshikhminReflectionFactor = EditorGUIUtility.TrTextContent("Specular Factor");
        public static readonly GUIContent AshikhminAu = EditorGUIUtility.TrTextContent("AU");
        public static readonly GUIContent AshikhminAv = EditorGUIUtility.TrTextContent("AV");

        public static readonly GUIContent GgxColor = EditorGUIUtility.TrTextContent("Color");
        public static readonly GUIContent GgxReflectionFactor = EditorGUIUtility.TrTextContent("Specular Factor");
        public static readonly GUIContent GgxRoughness = EditorGUIUtility.TrTextContent("Roughness");
    }

    private MaterialEditor materialEditor { get; set; }
    private bool firstTimeApply = true;
    private readonly MaterialHeaderScopeList materialScopeList = new MaterialHeaderScopeList(uint.MaxValue);

    // Surface properties
    private MaterialProperty baseMapProp { get; set; }
    private MaterialProperty lightInfluenceProp { get; set; }
    private MaterialProperty matcapProp { get; set; }
    private MaterialProperty specularModelProp { get; set; }

    // Blinn-Phong properties
    private MaterialProperty phongColorProp { get; set; }
    private MaterialProperty phongSpecularFactorProp { get; set; }
    private MaterialProperty phongRoughnessProp { get; set; }

    // Ashikhmin properties
    private MaterialProperty ashikhminColorProp { get; set; }
    private MaterialProperty ashikhminSpecularFactorProp { get; set; }
    private MaterialProperty ashikhminAUProp { get; set; }
    private MaterialProperty ashikhminAVProp { get; set; }

    // GGX properties
    private MaterialProperty ggxColorProp { get; set; }
    private MaterialProperty ggxSpecularFactorProp { get; set; }
    private MaterialProperty ggxRoughnessProp { get; set; }

    private MaterialProperty FindProperty(string propertyName, MaterialProperty[] properties)
    {
        return FindProperty(propertyName, properties, false);
    }

    private void FindProperties(MaterialProperty[] properties)
    {
        baseMapProp = FindProperty("_BaseColor", properties);
        lightInfluenceProp = FindProperty("_Light_Influence", properties);
        matcapProp = FindProperty("_Matcap", properties);
        specularModelProp = FindProperty("_SPECULAR_MODEL", properties);

        // Blinn-Phong
        phongColorProp = FindProperty("_Phong_Color", properties);
        phongSpecularFactorProp = FindProperty("_specular_float", properties);
        phongRoughnessProp = FindProperty("_roughness", properties);

        // Ashikhmin
        ashikhminColorProp = FindProperty("_Color", properties);
        ashikhminSpecularFactorProp = FindProperty("_Specular", properties);
        ashikhminAUProp = FindProperty("_AU", properties);
        ashikhminAVProp = FindProperty("_AV", properties);

        // GGX
        ggxColorProp = FindProperty("_GGX_COLOR", properties);
        ggxSpecularFactorProp = FindProperty("_GGX_specular", properties);
        ggxRoughnessProp = FindProperty("_GGX_roughness", properties);
    }

    private void OnOpenGUI()
    {
        materialScopeList.RegisterHeaderScope(
            Styles.SurfaceInputs,
            (uint)Expandable.SurfaceInputs,
            DrawSurfaceInputs);

        materialScopeList.RegisterHeaderScope(
            Styles.SpecularInputs,
            (uint)Expandable.SpecularInputs,
            DrawSpecularInputs);
    }

    public override void OnGUI(MaterialEditor materialEditorIn, MaterialProperty[] properties)
    {
        if (materialEditorIn == null)
        {
            throw new ArgumentNullException(nameof(materialEditorIn));
        }

        materialEditor = materialEditorIn;
        Material material = materialEditor.target as Material;

        FindProperties(properties);

        if (firstTimeApply)
        {
            OnOpenGUI();
            firstTimeApply = false;
        }

        ShaderPropertiesGUI(material);
    }

    private void ShaderPropertiesGUI(Material material)
    {
        if (material == null)
        {
            return;
        }

        materialScopeList.DrawHeaders(materialEditor, material);
    }

    private void DrawSurfaceInputs(Material material)
    {
        if (baseMapProp != null)
        {
            materialEditor.TexturePropertySingleLine(Styles.BaseMap, baseMapProp);
        }

        if (lightInfluenceProp != null)
        {
            materialEditor.ShaderProperty(lightInfluenceProp, Styles.LightInfluence);
        }
    }

    private void DrawSpecularInputs(Material material)
    {
        if (specularModelProp == null)
        {
            return;
        }

        EditorGUI.BeginChangeCheck();
        float oldValue = specularModelProp.floatValue;
        DoPopup(Styles.SpecularModel, specularModelProp, Styles.SpecularModelsNames);
        if (EditorGUI.EndChangeCheck())
        {
            float newValue = specularModelProp.floatValue;
            if (!Mathf.Approximately(oldValue, newValue))
            {
                OnSpecularModelChanges(material, (int)newValue);
            }
        }

        SpecularModels currentModel = (SpecularModels)(int)specularModelProp.floatValue;
        if (currentModel != SpecularModels.None)
        {
            DrawMatcapProperty();
        }

        if (currentModel == SpecularModels.BPhong)
        {
            DrawPhongProperties();
        }
        else if (currentModel == SpecularModels.Ashikhmin)
        {
            DrawAshikhminProperties();
        }
        else if (currentModel == SpecularModels.GGX)
        {
            DrawGGXProperties();
        }
    }

    private void DoPopup(GUIContent label, MaterialProperty property, string[] options)
    {
        if (property != null)
        {
            materialEditor.PopupShaderProperty(property, label, options);
        }
    }

    private void OnSpecularModelChanges(Material material, int modelIndex)
    {
        SpecularModels model = (SpecularModels)modelIndex;

        material.DisableKeyword("_SPECULAR_MODEL_NONE");
        material.DisableKeyword("_SPECULAR_MODEL_BPHONG");
        material.DisableKeyword("_SPECULAR_MODEL_ASHIKHIM");
        material.DisableKeyword("_SPECULAR_MODEL_ASHIKHMIN");
        material.DisableKeyword("_SPECULAR_MODEL_GGX");

        switch (model)
        {
            case SpecularModels.None:
                material.EnableKeyword("_SPECULAR_MODEL_NONE");
                break;
            case SpecularModels.BPhong:
                material.EnableKeyword("_SPECULAR_MODEL_BPHONG");
                break;
            case SpecularModels.Ashikhmin:
                // Matches the ASHIKHIM entry reference name in custom light.shadergraph
                material.EnableKeyword("_SPECULAR_MODEL_ASHIKHIM");
                break;
            case SpecularModels.GGX:
                material.EnableKeyword("_SPECULAR_MODEL_GGX");
                break;
        }

        EditorUtility.SetDirty(material);
    }

    private void DrawMatcapProperty()
    {
        if (matcapProp != null)
        {
            materialEditor.TexturePropertySingleLine(Styles.MatcapMap, matcapProp);
        }
    }

    private void DrawPhongProperties()
    {
        if (phongColorProp != null && phongSpecularFactorProp != null && phongRoughnessProp != null)
        {
            materialEditor.ShaderProperty(phongColorProp, Styles.PhongColor);
            materialEditor.ShaderProperty(phongSpecularFactorProp, Styles.PhongReflectionFactor);
            materialEditor.ShaderProperty(phongRoughnessProp, Styles.PhongRoughness);
        }
    }

    private void DrawAshikhminProperties()
    {
        if (ashikhminAUProp != null && ashikhminAVProp != null && ashikhminColorProp != null && ashikhminSpecularFactorProp != null)
        {
            materialEditor.ShaderProperty(ashikhminColorProp, Styles.AshikhminColor);
            materialEditor.ShaderProperty(ashikhminSpecularFactorProp, Styles.AshikhminReflectionFactor);
            materialEditor.ShaderProperty(ashikhminAUProp, Styles.AshikhminAu);
            materialEditor.ShaderProperty(ashikhminAVProp, Styles.AshikhminAv);
        }
    }

    private void DrawGGXProperties()
    {
        if (ggxColorProp != null && ggxSpecularFactorProp != null && ggxRoughnessProp != null)
        {
            materialEditor.ShaderProperty(ggxColorProp, Styles.GgxColor);
            materialEditor.ShaderProperty(ggxSpecularFactorProp, Styles.GgxReflectionFactor);
            materialEditor.ShaderProperty(ggxRoughnessProp, Styles.GgxRoughness);
        }
    }
}
