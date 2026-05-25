using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Gestiona el estado global del modo edición de nivel.
/// Coloca este componente en el mismo GameObject que tiene el componente Grid.
/// </summary>
public class GridEditorManager : MonoBehaviour
{
    public static GridEditorManager Instance { get; private set; }

    [Header("Estado")]
    [SerializeField] private bool _editModeActive = false;

    [Header("Prefabs disponibles (comprados)")]
    [Tooltip("Lista de prefabs que el jugador ha desbloqueado/comprado")]
    public List<FurniturePrefabData> availableFurniture = new();

    // Prefab actualmente seleccionado para colocar
    public FurniturePrefabData SelectedFurniture { get; private set; }

    // Objeto que está siendo "arrastrado" antes de colocarse
    public GameObject GhostObject { get; private set; }

    // Todos los objetos ya colocados en la escena, mapeados por celda
    private Dictionary<Vector3Int, PlacedFurniture> _placedObjects = new();

    // ── Eventos ──────────────────────────────────────────────────────────────
    public UnityEvent onEditModeEnter = new();
    public UnityEvent onEditModeExit  = new();
    public UnityEvent<FurniturePrefabData> onFurnitureSelected = new();

    // ── Refs internas ─────────────────────────────────────────────────────────
    private Grid _grid;

    // ─────────────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        _grid = GetComponent<Grid>();
    }

    // ── Modo edición ──────────────────────────────────────────────────────────

    public bool IsEditModeActive => _editModeActive;

    public void ToggleEditMode()
    {
        if (_editModeActive) ExitEditMode();
        else                 EnterEditMode();
    }

    public void EnterEditMode()
    {
        _editModeActive = true;
        onEditModeEnter.Invoke();
        Debug.Log("[GridEditor] Modo edición ACTIVADO");
    }

    public void ExitEditMode()
    {
        _editModeActive = false;
        DestroyGhost();
        SelectedFurniture = null;
        onEditModeExit.Invoke();
        Debug.Log("[GridEditor] Modo edición DESACTIVADO");
    }

    // ── Selección de mueble ───────────────────────────────────────────────────

    public void SelectFurniture(FurniturePrefabData data)
    {
        if (!_editModeActive) return;
        SelectedFurniture = data;
        DestroyGhost();
        CreateGhost(data);
        onFurnitureSelected.Invoke(data);
    }

    public void ClearSelection()
    {
        SelectedFurniture = null;
        DestroyGhost();
    }

    // ── Ghost (preview) ───────────────────────────────────────────────────────

    private void CreateGhost(FurniturePrefabData data)
    {
        GhostObject = Instantiate(data.prefab);
        SetGhostMaterial(GhostObject, true);
        // Desactiva colliders para que no interfiera con el raycast
        foreach (var col in GhostObject.GetComponentsInChildren<Collider>())
            col.enabled = false;
    }

    public void MoveGhost(Vector3 worldPosition, Quaternion rotation)
    {
        if (GhostObject == null) return;
        GhostObject.transform.position = worldPosition;
        GhostObject.transform.rotation = rotation;
    }

    public void SetGhostValid(bool valid)
    {
        if (GhostObject == null) return;
        SetGhostMaterial(GhostObject, valid);
    }

    private void SetGhostMaterial(GameObject ghost, bool valid)
    {
        Color c = valid
            ? new Color(0f, 1f, 0f, 0.4f)   // verde semitransparente
            : new Color(1f, 0f, 0f, 0.4f);   // rojo semitransparente

        foreach (var rend in ghost.GetComponentsInChildren<Renderer>())
        {
            // Necesitas materiales con modo Transparent o Fade
            foreach (var mat in rend.materials)
            {
                mat.color = c;
            }
        }
    }

    private void DestroyGhost()
    {
        if (GhostObject != null) Destroy(GhostObject);
        GhostObject = null;
    }

    // ── Colocación y eliminación ──────────────────────────────────────────────

    /// <summary>Devuelve true si la celda está libre.</summary>
    public bool IsCellFree(Vector3Int cell) => !_placedObjects.ContainsKey(cell);

    /// <summary>Coloca el mueble seleccionado en la celda dada.</summary>
    public bool PlaceFurniture(Vector3Int cell, Quaternion rotation)
    {
        if (SelectedFurniture == null) return false;
        if (!IsCellFree(cell)) return false;

        Vector3 worldPos = _grid.GetCellCenterWorld(cell);
        GameObject placed = Instantiate(SelectedFurniture.prefab, worldPos, rotation);

        var fi = placed.GetComponent<FurnitureItem>();
        if (fi == null) fi = placed.AddComponent<FurnitureItem>();
        fi.Init(SelectedFurniture, cell);

        _placedObjects[cell] = new PlacedFurniture { cell = cell, instance = placed, data = SelectedFurniture };
        Debug.Log($"[GridEditor] Colocado '{SelectedFurniture.displayName}' en celda {cell}");
        return true;
    }

    /// <summary>Elimina el mueble en la celda dada (si existe).</summary>
    public bool RemoveFurniture(Vector3Int cell)
    {
        if (!_placedObjects.TryGetValue(cell, out var pf)) return false;
        Destroy(pf.instance);
        _placedObjects.Remove(cell);
        Debug.Log($"[GridEditor] Eliminado objeto en celda {cell}");
        return true;
    }

    /// <summary>Devuelve el mueble colocado en esa celda, o null.</summary>
    public PlacedFurniture GetPlacedAt(Vector3Int cell)
    {
        _placedObjects.TryGetValue(cell, out var pf);
        return pf;
    }
}

// ── Tipos de datos ─────────────────────────────────────────────────────────────

[Serializable]
public class FurniturePrefabData
{
    public string displayName = "Objeto";
    public GameObject prefab;
    public Sprite icon;         // Para el menú UI
    [TextArea] public string description;
}

[Serializable]
public class PlacedFurniture
{
    public Vector3Int cell;
    public GameObject instance;
    public FurniturePrefabData data;
}
