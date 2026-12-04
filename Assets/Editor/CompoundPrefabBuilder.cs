using System;
using System.Collections.Generic;
using System.Text;
using ARKimia.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ARKimia.EditorTools
{
    public static class CompoundPrefabBuilder
    {
        private const string ModelsFolder = "Assets/Models/Senyawa";
        private const string PrefabsFolder = "Assets/Prefabs/AR";
        private const string CompoundsFolder = "Assets/Resources/ChemistryData/Compounds";
        private const float TargetMoleculeMaxRadius = 0.055f;

        private static readonly string[] CanonicalFormulas =
        {
            "H2O", "CO2", "NaCl", "CH4", "NH3"
        };

        [MenuItem("AR Kimia/Build Compound 3D Prefabs")]
        public static string BuildAllCompoundPrefabs()
        {
            EnsureFolderHierarchy(PrefabsFolder);

            var report = new StringBuilder();
            int builtCount = 0;

            for (int i = 0; i < CanonicalFormulas.Length; i++)
            {
                string formula = CanonicalFormulas[i];
                string fbxPath = $"{ModelsFolder}/{formula}.fbx";
                ConfigureModelImporter(fbxPath);

                GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxAsset == null)
                    throw new InvalidOperationException($"[CompoundPrefabBuilder] Failed to load FBX asset at {fbxPath}");

                GameObject temp = PrefabUtility.InstantiatePrefab(fbxAsset) as GameObject;
                if (temp == null)
                    throw new InvalidOperationException($"[CompoundPrefabBuilder] Failed to instantiate FBX prefab {fbxPath}");

                PrefabUtility.UnpackPrefabInstance(temp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                temp.transform.position = Vector3.zero;

                if (!TryComputeVertexBounds(temp, out Vector3 rawCentroid, out float rawMaxRadius))
                {
                    UnityEngine.Object.DestroyImmediate(temp);
                    throw new InvalidOperationException($"[CompoundPrefabBuilder] No mesh vertices found in {fbxPath}");
                }

                float scaleFactor = TargetMoleculeMaxRadius / rawMaxRadius;

                var root = new GameObject($"Prefab_Senyawa_{formula}");
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;

                var animContainer = new GameObject("Wadah_Animasi_Senyawa");
                animContainer.transform.SetParent(root.transform, false);
                animContainer.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                animContainer.transform.localScale = Vector3.one;
                var containerAnim = animContainer.AddComponent<AtomAnimator>();
                containerAnim.kecepatanPutar = new Vector3(12f, 36f, 8f);
                containerAnim.gunakanSumbuLokal = false;

                var modelPivot = new GameObject($"{formula}_Model");
                modelPivot.transform.SetParent(animContainer.transform, false);
                modelPivot.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                modelPivot.transform.localScale = Vector3.one;
                var modelAnim = modelPivot.AddComponent<AtomAnimator>();
                modelAnim.kecepatanPutar = new Vector3(8f, 45f, 4f);
                modelAnim.gunakanSumbuLokal = true;

                Quaternion preservedRot = temp.transform.localRotation;
                Vector3 preservedScale = temp.transform.localScale;
                temp.transform.SetParent(modelPivot.transform, false);
                temp.transform.localRotation = preservedRot;
                temp.transform.localScale = preservedScale * scaleFactor;
                temp.transform.localPosition = -rawCentroid * scaleFactor;

                StripColliders(root);
                DisableShadows(root);

                var dragCollider = root.AddComponent<SphereCollider>();
                dragCollider.radius = 0.05f;
                dragCollider.center = Vector3.zero;
                root.AddComponent<ARDraggable3D>();

                TryComputeVertexBounds(root, out Vector3 finalCentroid, out float finalMaxRadius);
                int rendererCount = root.GetComponentsInChildren<MeshRenderer>(true).Length;
                string shaderSummary = CollectMaterialSummary(root);

                string prefabPath = $"{PrefabsFolder}/Prefab_Senyawa_{formula}.prefab";
                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

                UnityEngine.Object.DestroyImmediate(root);

                if (savedPrefab == null)
                    throw new InvalidOperationException($"[CompoundPrefabBuilder] Failed to save prefab at {prefabPath}");

                AssignPrefabToCompound(formula, savedPrefab);
                builtCount++;

                report.AppendLine(
                    $"{formula}: renderers={rendererCount} rawR={rawMaxRadius:F4}m scale={scaleFactor:F4} finalMaxR={finalMaxRadius:F4}m centroidErr={finalCentroid.magnitude:F5}m shaders=[{shaderSummary}]");
            }

            AssetDatabase.SaveAssets();
            string summary = $"[CompoundPrefabBuilder] Built {builtCount}/5 compound prefabs.\n{report}";
            Debug.Log(summary);
            return summary;
        }

        private static void ConfigureModelImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException($"[CompoundPrefabBuilder] ModelImporter missing for {assetPath}");

            bool dirty = false;

            if (!Mathf.Approximately(importer.globalScale, 1f))
            {
                importer.globalScale = 1f;
                dirty = true;
            }
            if (importer.importCameras)
            {
                importer.importCameras = false;
                dirty = true;
            }
            if (importer.importLights)
            {
                importer.importLights = false;
                dirty = true;
            }
            if (importer.importAnimation)
            {
                importer.importAnimation = false;
                dirty = true;
            }
            if (importer.addCollider)
            {
                importer.addCollider = false;
                dirty = true;
            }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                dirty = true;
            }
            if (importer.materialLocation != ModelImporterMaterialLocation.InPrefab)
            {
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                dirty = true;
            }

            if (dirty)
                importer.SaveAndReimport();
        }

        private static bool TryComputeVertexBounds(GameObject root, out Vector3 centroid, out float maxRadius)
        {
            centroid = Vector3.zero;
            maxRadius = 0f;

            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            bool hasBounds = false;
            Bounds bounds = default;

            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null)
                    continue;

                Vector3[] verts = mf.sharedMesh.vertices;
                for (int v = 0; v < verts.Length; v++)
                {
                    Vector3 worldPt = mf.transform.TransformPoint(verts[v]);
                    if (!hasBounds)
                    {
                        bounds = new Bounds(worldPt, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(worldPt);
                    }
                }
            }

            if (!hasBounds)
                return false;

            centroid = bounds.center;
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null)
                    continue;

                Vector3[] verts = mf.sharedMesh.vertices;
                for (int v = 0; v < verts.Length; v++)
                {
                    Vector3 worldPt = mf.transform.TransformPoint(verts[v]);
                    float d = Vector3.Distance(worldPt, centroid);
                    if (d > maxRadius)
                        maxRadius = d;
                }
            }

            return maxRadius > 1e-6f;
        }

        private static void StripColliders(GameObject root)
        {
            Collider[] cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null)
                    UnityEngine.Object.DestroyImmediate(cols[i]);
            }
        }

        private static void DisableShadows(GameObject root)
        {
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                renderers[i].receiveShadows = false;
            }
        }

        private static string CollectMaterialSummary(GameObject root)
        {
            var items = new HashSet<string>();
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null)
                    {
                        items.Add("null");
                        continue;
                    }

                    string shader = mat.shader != null ? mat.shader.name : "null-shader";
                    Color baseCol = mat.HasProperty("_BaseColor")
                        ? mat.GetColor("_BaseColor")
                        : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.black);
                    items.Add($"{mat.name}:{shader}(base=({baseCol.r:F2},{baseCol.g:F2},{baseCol.b:F2}))");
                }
            }
            return string.Join("; ", items);
        }

        private static void AssignPrefabToCompound(string formula, GameObject prefab)
        {
            string assetPath = $"{CompoundsFolder}/{formula}.asset";
            CompoundSO compoundSo = AssetDatabase.LoadAssetAtPath<CompoundSO>(assetPath);
            if (compoundSo == null)
                throw new InvalidOperationException($"[CompoundPrefabBuilder] CompoundSO not found at {assetPath}");

            var so = new SerializedObject(compoundSo);
            SerializedProperty prop = so.FindProperty("moleculeModelPrefab");
            if (prop == null)
                throw new InvalidOperationException($"[CompoundPrefabBuilder] Property 'moleculeModelPrefab' missing on {assetPath}");

            prop.objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(compoundSo);
        }

        private static void EnsureFolderHierarchy(string targetFolder)
        {
            if (AssetDatabase.IsValidFolder(targetFolder))
                return;

            string[] parts = targetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
