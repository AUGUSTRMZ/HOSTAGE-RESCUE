
using UnityEngine;

// clase que controla el estado visual de los muros
public class WallController : MonoBehaviour
{
    [Header("Identificador")]

    // identificador unico de cada muro
    public int wallID = 0;

    [Header("Coordenadas del muro")]

    // fila de la primera casilla
    public int rowA;

    // columna de la primera casilla
    public int columnA;

    // fila de la segunda casilla
    public int rowB;

    // columna de la segunda casilla
    public int columnB;

    [Header("Componentes del muro")]

    // componente que muestra el modelo del muro
    public Renderer wallRenderer;

    // componente que representa la colision del muro
    public Collider wallCollider;

    [Header("Materiales")]

    // material que tiene el muro cuando esta intacto
    public Material intactMaterial;

    // material que tiene el muro cuando esta dañado
    public Material damagedMaterial;

    [Header("Estado del muro")]

    // cantidad de daño que tiene actualmente el muro
    [Range(0, 2)]
    public int damage = 0;

    // funcion que se ejecuta al iniciar el juego
    private void Awake()
    {
        // si no tenemos un renderer asignado
        if (wallRenderer == null)
        {
            // entonces buscamos el renderer del muro
            wallRenderer = GetComponent<Renderer>();
        }

        // si no tenemos un collider asignado
        if (wallCollider == null)
        {
            // entonces buscamos el collider del muro
            wallCollider = GetComponent<Collider>();
        }

        // si no tenemos un material intacto asignado
        // pero encontramos el renderer del muro
        if (intactMaterial == null && wallRenderer != null)
        {
            // entonces guardamos el material original
            intactMaterial = wallRenderer.sharedMaterial;
        }

        // aplicamos el estado inicial del muro
        SetDamage(damage);
    }

    // funcion para actualizar el daño recibido desde mesa
    public void SetDamage(int newDamage)
    {
        // limitamos el daño entre cero y dos
        damage = Mathf.Clamp(newDamage, 0, 2);

        // si encontramos el renderer del muro
        if (wallRenderer != null)
        {
            // si el daño es menor a dos
            // entonces mantenemos visible el muro
            wallRenderer.enabled = damage < 2;

            // si el muro no tiene daño
            if (damage == 0)
            {
                // si tenemos un material intacto
                if (intactMaterial != null)
                {
                    // entonces usamos el material original
                    wallRenderer.sharedMaterial = intactMaterial;
                }
            }

            // si el muro tiene un punto de daño
            else if (damage == 1)
            {
                // si tenemos un material dañado
                if (damagedMaterial != null)
                {
                    // entonces cambiamos el material del muro
                    wallRenderer.sharedMaterial = damagedMaterial;
                }
            }
        }

        // si encontramos el collider del muro
        if (wallCollider != null)
        {
            // si el muro tiene menos de dos daños
            // entonces mantenemos activa su colision
            // de lo contrario desactivamos su colision
            wallCollider.enabled = damage < 2;
        }
    }

    // funcion para saber si el muro esta destruido
    public bool IsDestroyed()
    {
        // si el daño es igual a dos
        // entonces el muro esta destruido
        return damage >= 2;
    }

    // funcion para regresar el muro a su estado original
    public void ResetWall()
    {
        // regresamos el daño del muro a cero
        SetDamage(0);
    }

    // prueba para agregar un punto de daño
    [ContextMenu("Dañar muro")]
    public void TestDamage()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // entonces agregamos un punto de daño
            SetDamage(damage + 1);
        }
    }

    // prueba para destruir completamente el muro
    [ContextMenu("Destruir muro")]
    public void TestDestroy()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // entonces establecemos el daño en dos
            SetDamage(2);
        }
    }

    // prueba para recuperar el muro
    [ContextMenu("Reparar muro")]
    public void TestReset()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // entonces regresamos el muro a su estado original
            ResetWall();
        }
    }
}
