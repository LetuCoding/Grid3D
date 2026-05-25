using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class GridExplorer : MonoBehaviour
{
    public GameObject prefab;
    private Grid _grid;
    private InputSystem_Actions _actions;
    [SerializeField] private LayerMask _sueloLayer;
    private bool _clickPressed;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _actions = new InputSystem_Actions();
        
        _actions.Enable();
        _grid = GetComponent<Grid>();
        
    }

    // Update is called once per frame
    void Update()
    {
        _clickPressed = _actions.UI.Click.WasPressedThisFrame();
        
        
        
        
        if (_clickPressed)
        {
            Ray ray = Camera.main.ScreenPointToRay(getMousePosition());
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, Mathf.Infinity, _sueloLayer))
            {
             PlacePrefabOnGrid(prefab, hit.point);
            }
        }
        

    }

    public Vector2 getMousePosition()
    {
        return Mouse.current.position.ReadValue();
    }


    public void PlacePrefabOnGrid(GameObject prefab, Vector3 position)
    {
        
        Vector3 cellCenter = _grid.GetCellCenterWorld(GetNearestCell(position));
        
        Instantiate(prefab, cellCenter, Quaternion.identity);
        
        
    }

    public Vector3Int GetNearestCell(Vector3 hit)
    {
        return _grid.WorldToCell(hit);

    }

    public void OnDrawGizmos()
    {
        if (_grid == null) return;

        Gizmos.color = Color.blue;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, _sueloLayer))
        {
            Vector3Int cell = _grid.WorldToCell(hit.point);
            Vector3 center = _grid.GetCellCenterWorld(cell);

            Gizmos.DrawWireCube(center, _grid.cellSize);
        }
    }
}
