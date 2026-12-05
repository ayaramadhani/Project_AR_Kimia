using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vuforia;

namespace ARKimia.EditorTools
{
    public static class ElementMarkerUpdater
    {
        private const string ArScenePath = "Assets/Scenes/ARScene.unity";
        private const string MarkersFolder = "Assets/TestMarkers/Unsur";

        private static readonly string[] CanonicalSymbols =
        {
            "H", "O", "C", "N", "Na", "Cl", "S", "Mg", "Ca", "Fe"
        };

        /// <summary>
        /// Batch entry point that reimports all 10 element textures and converts ARScene ImageTargets to Vuforia From Image mode.
        /// </summary>
        [MenuItem("AR Kimia/Update Element ImageTargets (From Image)")]
        public static void UpdateAllElementMarkersBatch()
        {
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;

            ConfigureMarkerTextures();

            Scene scene = EditorSceneManager.OpenScene(ArScenePath, OpenSceneMode.Single);
            Type previewType = typeof(ImageTargetBehaviour).Assembly.GetType("Vuforia.ImageTargetPreview");
            var report = new StringBuilder();

            for (int i = 0; i < CanonicalSymbols.Length; i++)
            {
                string sym = CanonicalSymbols[i];
                string texPath = $"{MarkersFolder}/{sym}.png";
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (tex == null)
                    throw new InvalidOperationException($"[ElementMarkerUpdater] Missing marker Texture2D at {texPath}");

                string targetName = $"ImageTarget_{sym}";
                GameObject targetGo = GameObject.Find(targetName);
                if (targetGo == null)
                    throw new InvalidOperationException($"[ElementMarkerUpdater] Missing {targetName} in ARScene.");

                ImageTargetBehaviour itb = targetGo.GetComponent<ImageTargetBehaviour>();
                if (itb == null)
                    throw new InvalidOperationException($"[ElementMarkerUpdater] Missing ImageTargetBehaviour on {targetName}.");

                Component preview = targetGo.GetComponent("Vuforia.ImageTargetPreview");
                if (preview == null && previewType != null)
                    preview = targetGo.AddComponent(previewType);

                string trackableName = $"Marker_{sym}";
                var itbSo = new SerializedObject(itb);
                SerializedProperty typeProp = itbSo.FindProperty("mImageTargetType");
                SetImageTypeToFromImage(typeProp);

                itbSo.FindProperty("mRuntimeTexture").objectReferenceValue = tex;
                itbSo.FindProperty("mDataSetPath").stringValue = string.Empty;
                itbSo.FindProperty("mTrackableName").stringValue = trackableName;
                itbSo.FindProperty("mWidth").floatValue = 0.1f;
                itbSo.FindProperty("mHeight").floatValue = 0.15f;
                itbSo.FindProperty("mAspectRatio").floatValue = 1.5f;
                itbSo.FindProperty("mInitializedInEditor").boolValue = true;
                itbSo.FindProperty("PreviewVisible").boolValue = true;
                itbSo.FindProperty("mMotionHint").enumValueIndex = 1;
                if (preview != null)
                    itbSo.FindProperty("mPreview").objectReferenceValue = preview;

                itbSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(itb);

                if (preview != null)
                {
                    var prevSo = new SerializedObject(preview);
                    prevSo.FindProperty("mTargetName").stringValue = trackableName;
                    prevSo.FindProperty("mDatasetName").stringValue = string.Empty;
                    prevSo.FindProperty("mObserverBehaviour").objectReferenceValue = itb;
                    prevSo.FindProperty("mCastedBehaviour").objectReferenceValue = itb;
                    prevSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(preview);
                }

                report.AppendLine($"{targetName}: tex={tex.width}x{tex.height} typeInt={typeProp.intValue} track={trackableName}");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ArScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[ElementMarkerUpdater] Updated 10 ImageTargets to From Image mode.\n{report}");
        }

        /// <summary>
        /// Runs marker update followed by full AR and Quiz verification in a single batch pass.
        /// </summary>
        public static void UpdateAndVerifyBatch()
        {
            UpdateAllElementMarkersBatch();
            EditorSceneManager.OpenScene(ArScenePath, OpenSceneMode.Single);
            MixingCartVerificationRunner.VerifyMechanicsInMemory();
            Debug.Log("[ElementMarkerUpdater] MixingCartVerificationRunner PASSED.");
            QuizVerificationRunner.VerifyQuizBatch();
            EditorSceneManager.OpenScene(ArScenePath, OpenSceneMode.Single);
            Debug.Log("[ElementMarkerUpdater] ALL MARKER UPDATE + FULL VERIFICATION PASSED.");
        }

        private static void ConfigureMarkerTextures()
        {
            for (int i = 0; i < CanonicalSymbols.Length; i++)
            {
                string texPath = $"{MarkersFolder}/{CanonicalSymbols[i]}.png";
                var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (importer == null)
                    throw new InvalidOperationException($"[ElementMarkerUpdater] TextureImporter missing at {texPath}");

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Default)
                {
                    importer.textureType = TextureImporterType.Default;
                    dirty = true;
                }
                if (!importer.isReadable)
                {
                    importer.isReadable = true;
                    dirty = true;
                }
                if (importer.npotScale != TextureImporterNPOTScale.None)
                {
                    importer.npotScale = TextureImporterNPOTScale.None;
                    dirty = true;
                }
                if (!importer.sRGBTexture)
                {
                    importer.sRGBTexture = true;
                    dirty = true;
                }
                if (importer.maxTextureSize < 2048)
                {
                    importer.maxTextureSize = 2048;
                    dirty = true;
                }

                if (dirty)
                    importer.SaveAndReimport();
            }
        }

        private static void SetImageTypeToFromImage(SerializedProperty typeProp)
        {
            if (typeProp == null)
                throw new InvalidOperationException("[ElementMarkerUpdater] SerializedProperty 'mImageTargetType' missing.");

            if (typeProp.propertyType == SerializedPropertyType.Enum && typeProp.enumNames != null)
            {
                for (int i = 0; i < typeProp.enumNames.Length; i++)
                {
                    if (string.Equals(typeProp.enumNames[i], "IMAGE", StringComparison.OrdinalIgnoreCase))
                    {
                        typeProp.enumValueIndex = i;
                        return;
                    }
                }
            }

            typeProp.intValue = 3;
        }
    }
}
