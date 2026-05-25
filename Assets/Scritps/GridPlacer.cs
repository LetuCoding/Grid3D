using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gestiona el input del jugador dentro del modo edición:
/// colocar, rotar y eliminar muebles.
/// Coloca este componente en el mismo GameObject que GridEditorManager.
/// </summary>
[RequireComponent(typeof(GridEditorManager))]
public class GridPlacer : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] private LayerMask _sueloLayer;
    [SerializeField] private LayerMask _furnitureLayer;
    [SerializeField] private float _rotationStep = 90f;

    [Header("Input Actions (genera desde el InputActionAsset)")]
    private InputSystem_Actions _actions;

    // ── Estado interno ────────────────────────────────────────────────────────
    private Grid         _grid;
    private GridEditorManager _manager;
    private Camera       _cam;

    private Vector3Int   _currentCell;
    private Quaternion   _currentRotation = Quaternion.identity;
    private int          _rotationSteps   = 0;   // múltiplos de _rotationStep

    // ─────────────────────────────────────────────────────────────────────────

    void Awake()
    {
        _grid    = GetComponent<Grid>();
        _manager = GetComponent<GridEditorManager>();
        _cam     = Camera.main;

        _actions = new InputSystem_Actions();
        _actions.Enable();
    }

    void OnDisable() => _actions.Disable();

    // ─────────────────────────────────────────────────────────────────────────

    void Update()
    {
        if (!_manager.IsEditModeActive) return;

        UpdateCurrentCell();
        HandlePlacement();
        HandleRotation();
        HandleRemoval();
        HandleCancelSelection();
    }

    // ── Raycast al suelo ──────────────────────────────────────────────────────

    private void UpdateCurrentCell()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = _cam.ScreenPointToRay(mousePos);

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, _sueloLayer))
        {
            _currentCell = _grid.WorldToCell(hit.point);
            Vector3 cellCenter = _grid.GetCellCenterWorld(_currentCell);

            bool isFree = _manager.IsCellFree(_currentCell);
            _manager.MoveGhost(cellCenter, _currentRotation);
            _manager.SetGhostValid(isFree);
        }
    }

    // ── Colocar (clic izquierdo) ──────────────────────────────────────────────

    private void HandlePlacement()
    {
        // Solo si hay un mueble seleccionado
        if (_manager.SelectedFurniture == null) return;
        if (!_actions.UI.Click.WasPressedThisFrame()) return;

        // Evita colocar si el puntero está sobre UI
        if (IsPointerOverUI()) return;

        bool placed = _manager.PlaceFurniture(_currentCell, _currentRotation);
        if (!placed)
            Debug.Log("[GridPlacer] Celda ocupada, no se puede colocar.");
    }

    // ── Rotar (tecla R) ───────────────────────────────────────────────────────

    private void HandleRotation()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            _rotationSteps = (_rotationSteps + 1) % Mathf.RoundToInt(360f / _rotationStep);
            _currentRotation = Quaternion.Euler(0f, _rotationSteps * _rotationStep, 0f);
        }
    }

    // ── Eliminar (clic derecho sobre un mueble) ───────────────────────────────

    private void HandleRemoval()
    {
        // Clic derecho
        if (!Mouse.current.rightButton.wasPressedThisFrame) return;
        if (IsPointerOverUI()) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = _cam.ScreenPointToRay(mousePos);

        // Intenta golpear un mueble colocado
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, _furnitureLayer))
        {
            var fi = hit.collider.GetComponentInParent<FurnitureItem>();
            if (fi != null)
            {
                _manager.RemoveFurniture(fi.OccupiedCell);
                return;
            }
        }

        // Si no hay mueble seleccionado, intenta eliminar en la celda bajo el cursor
        if (_manager.SelectedFurniture == null)
        {
            if (Physics.Raycast(ray, out RaycastHit hitFloor, Mathf.Infinity, _sueloLayer))
            {
                Vector3Int cell = _grid.WorldToCell(hitFloor.point);
                _manager.RemoveFurniture(cell);
            }
        }
    }

    // ── Cancelar selección (Escape) ───────────────────────────────────────────

    private void HandleCancelSelection()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            _manager.ClearSelection();
            _rotationSteps   = 0;
            _currentRotation = Quaternion.identity;
        }
    }

    // ── Utilidad ──────────────────────────────────────────────────────────────

    private bool IsPointerOverUI()
    {
        return UnityEngine.EventSystems.EventSystem.current != null &&
               UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
    }

    // ── Gizmos (editor only) ──────────────────────────────────────────────────

    void OnDrawGizmos()
    {
        if (_grid == null || _cam == null) return;
        if (!Application.isPlaying) return;

        Gizmos.color = Color.cyan;
        Vector3 center = _grid.GetCellCenterWorld(_currentCell);
        Gizmos.DrawWireCube(center, _grid.cellSize);
    }
}
