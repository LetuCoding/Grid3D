using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UI del modo edición. Necesita un Canvas en la escena.
/// 
/// JERARQUÍA SUGERIDA:
/// Canvas
///   └── EditorPanel (este script va aquí)
///         ├── Header
///         │     └── TitleText (TMP)
///         ├── FurnitureScrollView
///         │     └── Viewport/Content  ← assign furnitureContent
///         ├── InfoPanel
///         │     ├── SelectedNameText (TMP)
///         │     └── HintText (TMP)
///         └── CloseButton
/// 
/// El botón de abrir/cerrar modo edición (EditModeToggle) puede estar fuera del panel.
/// </summary>
public class EditorUI : MonoBehaviour
{
    [Header("Panel principal")]
    [SerializeField] private GameObject _editorPanel;

    [Header("Contenido del scroll (donde van los botones)")]
    [SerializeField] private Transform _furnitureContent;

    [Header("Textos informativos")]
    [SerializeField] private TMP_Text _selectedNameText;
    [SerializeField] private TMP_Text _hintText;

    [Header("Prefab del botón de mueble")]
    [Tooltip("Prefab con un Button + Image + TMP_Text para el icono y nombre")]
    [SerializeField] private GameObject _furnitureButtonPrefab;

    // ── Refs ──────────────────────────────────────────────────────────────────
    private GridEditorManager _manager;
    private List<GameObject>  _spawnedButtons = new();

    // ─────────────────────────────────────────────────────────────────────────

    void Start()
    {
        _manager = GridEditorManager.Instance;
        if (_manager == null)
        {
            Debug.LogError("[EditorUI] GridEditorManager no encontrado en la escena.");
            return;
        }

        _manager.onEditModeEnter.AddListener(OnEditEnter);
        _manager.onEditModeExit.AddListener(OnEditExit);
        _manager.onFurnitureSelected.AddListener(OnFurnitureSelected);

        _editorPanel.SetActive(false);
        UpdateHint(null);
    }

    // ── Botón toggle modo edición (llámalo desde el Inspector del botón) ──────

    public void OnEditModeButtonPressed()
    {
        _manager.ToggleEditMode();
    }

    // ── Callbacks del manager ─────────────────────────────────────────────────

    private void OnEditEnter()
    {
        _editorPanel.SetActive(true);
        PopulateFurnitureList();
        UpdateHint(null);
    }

    private void OnEditExit()
    {
        _editorPanel.SetActive(false);
        ClearFurnitureList();
    }

    private void OnFurnitureSelected(FurniturePrefabData data)
    {
        if (_selectedNameText != null)
            _selectedNameText.text = data.displayName;

        UpdateHint(data);
    }

    // ── Generación dinámica de botones ────────────────────────────────────────

    private void PopulateFurnitureList()
    {
        ClearFurnitureList();

        foreach (var furnitureData in _manager.availableFurniture)
        {
            if (_furnitureButtonPrefab == null)
            {
                // Fallback: crea un botón básico por código
                CreateFallbackButton(furnitureData);
                continue;
            }

            GameObject btn = Instantiate(_furnitureButtonPrefab, _furnitureContent);
            _spawnedButtons.Add(btn);

            // Nombre
            var label = btn.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = furnitureData.displayName;

            // Icono
            var images = btn.GetComponentsInChildren<Image>();
            if (furnitureData.icon != null && images.Length > 1)
                images[1].sprite = furnitureData.icon; // asume que images[0] es el background

            // Clic
            var fd  = furnitureData; // captura para lambda
            var button = btn.GetComponent<Button>();
            if (button != null)
                button.onClick.AddListener(() => _manager.SelectFurniture(fd));
        }
    }

    private void CreateFallbackButton(FurniturePrefabData data)
    {
        // Crea un botón básico sin prefab asignado
        var go  = new GameObject($"Btn_{data.displayName}");
        go.transform.SetParent(_furnitureContent, false);
        _spawnedButtons.Add(go);

        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(120f, 120f);

        var img = go.AddComponent<Image>();
        img.color = new Color(0.2f, 0.2f, 0.2f);

        var btn = go.AddComponent<Button>();
        var fd  = data;
        btn.onClick.AddListener(() => _manager.SelectFurniture(fd));

        // Texto hijo
        var textGo = new GameObject("Label");
        textGo.transform.SetParent(go.transform, false);
        var txt = textGo.AddComponent<TextMeshProUGUI>();
        txt.text      = data.displayName;
        txt.fontSize  = 14f;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color     = Color.white;

        var txtRt = textGo.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;
    }

    private void ClearFurnitureList()
    {
        foreach (var btn in _spawnedButtons)
            Destroy(btn);
        _spawnedButtons.Clear();
    }

    // ── Hints ─────────────────────────────────────────────────────────────────

    private void UpdateHint(FurniturePrefabData selected)
    {
        if (_hintText == null) return;

        if (selected == null)
            _hintText.text = "Selecciona un objeto del menú para colocarlo.";
        else
            _hintText.text = $"<b>Clic izq.</b> para colocar  •  <b>R</b> para rotar  •  <b>Clic der.</b> para eliminar  •  <b>Esc</b> para cancelar";
    }
}
