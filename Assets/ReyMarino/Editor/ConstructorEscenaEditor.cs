using System.Collections.Generic;
using ReyMarino.Controllers;
using ReyMarino.Utils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ReyMarino.EditorTools
{
    /// <summary>Construye la escena única de la app con UIDocument, AppController y BatteryOptimizer.</summary>
    public static class ConstructorEscenaEditor
    {
        private const string RutaEscena = "Assets/ReyMarino/Scenes/MainScene.unity";
        private const string RutaUxml = "Assets/ReyMarino/UI/UXML/MainScreen.uxml";
        private const string RutaPanelSettings = "Assets/ReyMarino/UI/ReyMarinoPanelSettings.asset";
        private const string CarpetaEscenas = "Assets/ReyMarino/Scenes";

        [MenuItem("ReyMarino/2. Construir Escena Principal", false, 2)]
        public static void ConstruirEscenaPrincipal()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[ReyMarino] Sal de Play Mode antes de reconstruir la escena.");
                return;
            }

            VisualTreeAsset uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(RutaUxml);
            PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(RutaPanelSettings);

            if (uxml == null || panelSettings == null)
            {
                Debug.LogError("[ReyMarino] Faltan " + RutaUxml + " o " + RutaPanelSettings +
                               ". Ejecuta primero 'ReyMarino/1. Generar Catálogo Base'.");
                return;
            }

            AsegurarCarpetaEscenas();
            EditorSceneManager.SaveOpenScenes();

            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CrearCamara();
            CrearLuz();
            CrearEventSystem();
            ConfigurarPanelSettings(panelSettings);

            var app = new GameObject("ReyMarinoApp");
            UIDocument documento = app.AddComponent<UIDocument>();
            documento.panelSettings = panelSettings;
            documento.visualTreeAsset = uxml;
            documento.sortingOrder = 0;
            EditorUtility.SetDirty(documento);

            AppController controlador = app.AddComponent<AppController>();
            BatteryOptimizer bateria = app.AddComponent<BatteryOptimizer>();
            EditorUtility.SetDirty(controlador);
            EditorUtility.SetDirty(bateria);

            var serializado = new SerializedObject(controlador);
            SerializedProperty campoDocumento = serializado.FindProperty("_documento");
            SerializedProperty campoBateria = serializado.FindProperty("_bateria");

            if (campoDocumento != null)
            {
                campoDocumento.objectReferenceValue = documento;
            }

            if (campoBateria != null)
            {
                campoBateria.objectReferenceValue = bateria;
            }

            serializado.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(app);

            EditorSceneManager.MarkSceneDirty(escena);
            bool guardada = EditorSceneManager.SaveScene(escena, RutaEscena);

            if (guardada)
            {
                RegistrarEnBuildSettings();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Selection.activeGameObject = app;
                Debug.Log("[ReyMarino] Escena principal construida y guardada en " + RutaEscena + ".");
            }
            else
            {
                Debug.LogError("[ReyMarino] No se pudo guardar la escena en " + RutaEscena + ".");
            }
        }

        private static void ConfigurarPanelSettings(PanelSettings panelSettings)
        {
            panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution = new Vector2Int(1080, 1920);
            panelSettings.match = 0.5f;
            EditorUtility.SetDirty(panelSettings);
        }

        private static void CrearCamara()
        {
            var camaraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camaraGo.tag = "MainCamera";
            camaraGo.transform.position = new Vector3(0f, 0f, -10f);

            Camera camara = camaraGo.GetComponent<Camera>();
            camara.clearFlags = CameraClearFlags.SolidColor;
            camara.backgroundColor = new Color32(0xFB, 0xF6, 0xEE, 0xFF);
            camara.orthographic = true;
            camara.orthographicSize = 5f;
            camara.nearClipPlane = 0.1f;
            camara.farClipPlane = 100f;
        }

        private static void CrearLuz()
        {
            var luzGo = new GameObject("Directional Light", typeof(Light));
            luzGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Light luz = luzGo.GetComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 1f;
            luz.color = Color.white;
        }

        private static void CrearEventSystem()
        {
            var eventosGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            InputSystemUIInputModule modulo = eventosGo.GetComponent<InputSystemUIInputModule>();
            modulo.AssignDefaultActions();
            EditorUtility.SetDirty(modulo);
        }

        private static void RegistrarEnBuildSettings()
        {
            var escenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool existe = false;

            for (int i = 0; i < escenas.Count; i++)
            {
                if (escenas[i].path == RutaEscena)
                {
                    escenas[i].enabled = true;
                    existe = true;
                    break;
                }
            }

            if (!existe)
            {
                escenas.Insert(0, new EditorBuildSettingsScene(RutaEscena, true));
            }

            EditorBuildSettings.scenes = escenas.ToArray();
        }

        private static void AsegurarCarpetaEscenas()
        {
            if (AssetDatabase.IsValidFolder(CarpetaEscenas))
            {
                return;
            }

            AssetDatabase.CreateFolder("Assets/ReyMarino", "Scenes");
        }
    }
}
