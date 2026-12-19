using UnityEngine;
using UnityEngine.UI;

// Figma marker drawn with three vertices; independent of font glyph support.
public sealed class _RefillArrow : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = GetPixelAdjustedRect();
        mesh.AddVert(new Vector3(r.xMin,r.yMin), color, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMin,r.yMax), color, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMax,r.center.y), color, Vector2.zero);
        mesh.AddTriangle(0,1,2);
    }
}
