using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TrashEmpire.Editor
{
    // Null runtime resources are automatically repopulated by URP. Strip the
    // debug-only resource group when serializing the release player instead.
    internal sealed class StripWebDebugShaders : IRenderPipelineGraphicsSettingsStripper<UniversalRenderPipelineDebugShaders>
    {
        public bool active => EditorUserBuildSettings.activeBuildTarget==BuildTarget.WebGL && !EditorUserBuildSettings.development;
        public bool CanRemoveSettings(UniversalRenderPipelineDebugShaders settings) => true;
    }

    internal sealed class WebShaderScope : IDisposable
    {
        // Unity can reload the renderer assets during a player build, invalidating
        // SerializedProperty references. Preserve their exact serialized form.
        readonly Dictionary<string,byte[]> originals = new();

        public WebShaderScope()
        {
            try
            {
                var copy=Load("WebCopy");
                var stencil=Load("WebStencilDither");
                Replace("UniversalRenderPipelineGlobalSettings",copy,stencil);
                Replace("Mobile_Renderer",null,null);
                Replace("PC_Renderer",null,null);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        static Shader Load(string name)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>($"Assets/Game/Art/WebGL/{name}.shader");
            if(!shader || ShaderUtil.ShaderHasError(shader))
                throw new BuildFailedException($"WebGL shader missing or invalid: {name}");
            return shader;
        }

        void Replace(string name,Shader copy,Shader stencil)
        {
            var path=$"Assets/Settings/{name}.asset";
            var asset=AssetDatabase.LoadMainAssetAtPath(path);
            if(!asset) throw new BuildFailedException($"Missing render settings: {name}");
            AssetDatabase.SaveAssetIfDirty(asset);
            originals.Add(path,File.ReadAllBytes(path));
            using var settings=new SerializedObject(asset);
            var property=settings.GetIterator();
            bool foundCopy=false,foundStencil=false;
            while(property.Next(true))
            {
                if(property.propertyType!=SerializedPropertyType.ObjectReference ||
                    property.objectReferenceValue is not Shader original) continue;
                switch(original.name)
                {
                    case "Hidden/CoreSRP/CoreCopy" when copy:
                        foundCopy=true;
                        property.objectReferenceValue=copy;
                        break;
                    case "Hidden/Universal Render Pipeline/StencilDitherMaskSeed" when stencil:
                        foundStencil=true;
                        property.objectReferenceValue=stencil;
                        break;
                    case "Hidden/Universal/HDRDebugView" when !copy:
                        // Legacy references on renderer assets bypass graphics settings stripping.
                        property.objectReferenceValue=null;
                        break;
                }
            }
            if(copy && (!foundCopy || !foundStencil))
                throw new BuildFailedException("Check WebGL shader bindings after the URP upgrade.");
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        public void Dispose()
        {
            foreach(var pair in originals)
                File.WriteAllBytes(pair.Key,pair.Value);
            foreach(var path in originals.Keys)
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            originals.Clear();
        }
    }
}
