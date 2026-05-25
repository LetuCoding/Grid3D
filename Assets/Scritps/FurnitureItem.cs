using UnityEngine;

/// <summary>
/// Componente que se añade automáticamente a cada mueble colocado en la escena.
/// Guarda qué celda ocupa y qué tipo de mueble es.
/// El layer de este objeto debe ser "Furniture" para que GridPlacer pueda detectarlo.
/// </summary>
public class FurnitureItem : MonoBehaviour
{
    public Vector3Int        OccupiedCell { get; private set; }
    public FurniturePrefabData Data        { get; private set; }

    /// <summary>Llamado por GridEditorManager al instanciar el objeto.</summary>
    public void Init(FurniturePrefabData data, Vector3Int cell)
    {
        Data         = data;
        OccupiedCell = cell;

        // Asegura que el objeto está en el layer "Furniture"
        // (créalo en Edit > Project Settings > Tags and Layers)
        int furnitureLayer = LayerMask.NameToLayer("Furniture");
        if (furnitureLayer >= 0)
            SetLayerRecursively(gameObject, furnitureLayer);
        else
            Debug.LogWarning("[FurnitureItem] Crea un layer llamado 'Furniture' en Project Settings.");
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}
