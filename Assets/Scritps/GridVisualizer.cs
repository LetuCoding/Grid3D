using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dibuja visualmente el grid en runtime usando LineRenderer o un plano de tiles.
/// Solo visible cuando el modo edición está activo.
/// 
/// CONFIGURACIÓN:
///  - Añade este componente al mismo GameObject que GridEditorManager.
///  - Asigna un material con shader Unlit/Color o Sprites/Default para las líneas.
///  - El grid se dibuja en el plano Y = floorY, que debes ajustar a la altura del suelo.
/// </summary>
[RequireComponent(typeof(GridEditorManager))]
public class GridVisualizer : MonoBehaviour
{
    [Header("Visualización")]
    [SerializeField] private Material _lineMaterial;
    [SerializeField] private Color    _lineColor        = new Color(1f, 1f, 1f, 0.25f);
    [SerializeField] private Color    _occupiedColor    = new Color(1f, 0f, 0f, 0.35f);
    [SerializeField] private Color    _hoverColor       = new Color(0f, 1f, 1f, 0.45f);

    [Header("Tamaño del grid mostrado")]
    [SerializeField] private int   _gridRadiusX  = 10;   // celdas a cada lado en X
    [SerializeField] private int   _gridRadiusZ  = 10;   // celdas a cada lado en Z
    [SerializeField] private float _floorY       = 0f;   // altura del suelo

    [Header("Highlight de celda hover")]
    [SerializeField] private GameObject _cellHighlightPrefab;  // quad plano, asignado en Inspector
    // Si no asignas prefab, se usará un quad genérico creado por código.

    // ── Refs ──────────────────────────────────────────────────────────────────
    private Grid               _grid;
    private GridEditorManager  _manager;

    private GameObject         _gridRoot;       // padre de todas las líneas
    private List<LineRenderer> _lines = new();

    private GameObject         _hoverHighlight; // quad sobre la celda actual
    private Vector3Int         _lastHoveredCell = new Vector3Int(int.MinValue, 0, 0);

    // ─────────────────────────────────────────────────────────────────────────

    void Awake()
    {
        _grid    = GetComponent<Grid>();
        _manager = GetComponent<GridEditorManager>();

        BuildGridLines();
        CreateHoverHighlight();

        SetGridVisible(false);
    }

    void OnEnable()
    {
        _manager.onEditModeEnter.AddListener(OnEditEnter);
        _manager.onEditModeExit.AddListener(OnEditExit);
    }

    void OnDisable()
    {
        _manager.onEditModeEnter.RemoveListener(OnEditEnter);
        _manager.onEditModeExit.RemoveListener(OnEditExit);
    }

    // ─────────────────────────────────────────────────────────────────────────

    void Update()
    {
        if (!_manager.IsEditModeActive) return;

        UpdateHoverHighlight();
    }

    // ── Construcción de líneas ────────────────────────────────────────────────

    private void BuildGridLines()
    {
        _gridRoot = new GameObject("GridVisualizer_Lines");
        _gridRoot.transform.SetParent(transform, false);

        Vector3 cellSize = _grid.cellSize;
        float startX = -_gridRadiusX * cellSize.x;
        float endX   =  _gridRadiusX * cellSize.x;
        float startZ = -_gridRadiusZ * cellSize.z;
        float endZ   =  _gridRadiusZ * cellSize.z;

        // Líneas paralelas a Z (columnas)
        for (int ix = -_gridRadiusX; ix <= _gridRadiusX; ix++)
        {
            float x = ix * cellSize.x;
            CreateLine(
                new Vector3(x, _floorY + 0.01f, startZ),
                new Vector3(x, _floorY + 0.01f, endZ)
            );
        }

        // Líneas paralelas a X (filas)
        for (int iz = -_gridRadiusZ; iz <= _gridRadiusZ; iz++)
        {
            float z = iz * cellSize.z;
            CreateLine(
                new Vector3(startX, _floorY + 0.01f, z),
                new Vector3(endX,   _floorY + 0.01f, z)
            );
        }
    }

    private void CreateLine(Vector3 start, Vector3 end)
    {
        var go = new GameObject("GridLine");
        go.transform.SetParent(_gridRoot.transform, false);

        var lr = go.AddComponent<LineRenderer>();
        lr.material      = _lineMaterial != null ? _lineMaterial : CreateDefaultMaterial();
        lr.startColor    = _lineColor;
        lr.endColor      = _lineColor;
        lr.startWidth    = 0.02f;
        lr.endWidth      = 0.02f;
        lr.positionCount = 2;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        lr.useWorldSpace = false;

        _lines.Add(lr);
    }

    private Material CreateDefaultMaterial()
    {
        var mat = new Material(Shader.Find("Unlit/Color"));
        mat.color = _lineColor;
        return mat;
    }

    // ── Hover highlight ───────────────────────────────────────────────────────

    private void CreateHoverHighlight()
    {
        if (_cellHighlightPrefab != null)
        {
            _hoverHighlight = Instantiate(_cellHighlightPrefab);
        }
        else
        {
            // Quad genérico
            _hoverHighlight = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(_hoverHighlight.GetComponent<Collider>());
            _hoverHighlight.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var mat = new Material(Shader.Find("Unlit/Color"));
            mat.color = _hoverColor;
            _hoverHighlight.GetComponent<Renderer>().material = mat;
        }

        // Tamaño = celda del grid (X y Z)
        Vector3 cs = _grid.cellSize;
        _hoverHighlight.transform.localScale = new Vector3(cs.x * 0.95f, cs.z * 0.95f, 1f);
        _hoverHighlight.SetActive(false);
    }

    private void UpdateHoverHighlight()
    {
        // Raycast al suelo desde el ratón
        Ray ray = Camera.main.ScreenPointToRay(UnityEngine.InputSystem.Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity)) return;

        Vector3Int cell   = _grid.WorldToCell(hit.point);
        Vector3    center = _grid.GetCellCenterWorld(cell);
        center.y = _floorY + 0.015f;

        _hoverHighlight.transform.position = center;

        // Color según si está libre u ocupada
        bool occupied = !_manager.IsCellFree(cell);
        var  rend     = _hoverHighlight.GetComponent<Renderer>();
        if (rend != null)
            rend.material.color = occupied ? _occupiedColor : _hoverColor;

        _hoverHighlight.SetActive(true);
        _lastHoveredCell = cell;
    }

    // ── Visibilidad ───────────────────────────────────────────────────────────

    private void SetGridVisible(bool visible)
    {
        if (_gridRoot != null) _gridRoot.SetActive(visible);
        if (_hoverHighlight != null) _hoverHighlight.SetActive(visible);
    }

    private void OnEditEnter() => SetGridVisible(true);
    private void OnEditExit()  => SetGridVisible(false);
}
