using UnityEngine;

/// <summary>
/// Dibuja un área verde interactiva en la vista de Escena para que
/// los colisionadores invisibles sean fáciles de ver y seleccionar haciendo clic sobre ellos.
/// </summary>
[ExecuteInEditMode]
public class MuroColisionHelper : MonoBehaviour
{
    private BoxCollider2D boxCollider;

    void OnDrawGizmos()
    {
        if (boxCollider == null)
        {
            boxCollider = GetComponent<BoxCollider2D>();
        }

        if (boxCollider != null)
        {
            // Guardamos la matriz original de Gizmos
            Matrix4x4 matrixOriginal = Gizmos.matrix;

            // Aplicamos la matriz del objeto para que tome en cuenta la posición, rotación y escala real
            Gizmos.matrix = transform.localToWorldMatrix;

            // Dibujar el interior verde semi-transparente en espacio local
            Gizmos.color = new Color(0f, 1f, 0f, 0.25f);
            Vector3 centroLocal = (Vector3)boxCollider.offset;
            Vector3 tamanoLocal = new Vector3(boxCollider.size.x, boxCollider.size.y, 0.01f);
            Gizmos.DrawCube(centroLocal, tamanoLocal);

            // Dibujar el contorno verde más fuerte en espacio local
            Gizmos.color = new Color(0f, 1f, 0f, 0.75f);
            Gizmos.DrawWireCube(centroLocal, tamanoLocal);

            // Restauramos la matriz original
            Gizmos.matrix = matrixOriginal;
        }
    }
}
