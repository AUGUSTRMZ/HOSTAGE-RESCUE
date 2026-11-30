
using UnityEngine;

// clase que controla la apariencia de las bombas
public class BombController : MonoBehaviour
{
    [Header("Identificador")]

    // identificador de la bomba
    public int bombID;

    [Header("Posicion")]

    // fila donde se encuentra la bomba
    public int row;

    // columna donde se encuentra la bomba
    public int column;

    // referencia a nuestra cuadricula
    public GridManager grid;

    // altura de la bomba respecto al suelo
    public float heightOffset = 0f;

    [Header("Componentes")]

    // objeto que contiene el modelo de la bomba
    public GameObject bombModel;

    // efecto visual opcional de la detonacion
    public ParticleSystem explosionEffect;

    // indica si la bomba ya fue detonada
    public bool detonated = false;

    // funcion para colocar la bomba en una casilla
    public void SetPosition(int newRow, int newColumn)
    {
        // si no tenemos una cuadricula valida
        if (grid == null || grid.origin == null)
            return;

        // si la casilla no existe
        if (!grid.IsValidPosition(newRow, newColumn))
            return;

        // actualizamos la fila
        row = newRow;

        // actualizamos la columna
        column = newColumn;

        // obtenemos el centro de la casilla
        Vector3 position = grid.GetWorldPosition(row, column);

        // ajustamos la altura de la bomba
        position.y += heightOffset;

        // colocamos la bomba en su nueva posicion
        transform.position = position;
    }

    // funcion que representa la detonacion enviada por mesa
    public void Detonate()
    {
        // si la bomba ya fue detonada
        if (detonated)
            return;

        // registramos que la bomba detono
        detonated = true;

        // si tenemos un modelo asignado
        if (bombModel != null)
        {
            // entonces ocultamos la bomba
            bombModel.SetActive(false);
        }

        // si tenemos un efecto visual
        if (explosionEffect != null)
        {
            // entonces reproducimos el efecto
            explosionEffect.Play();
        }
    }

    // funcion para recuperar la bomba al reiniciar
    public void ResetBomb()
    {
        // regresamos al estado inicial
        detonated = false;

        // si tenemos un modelo asignado
        if (bombModel != null)
        {
            // entonces mostramos nuevamente la bomba
            bombModel.SetActive(true);
        }

        // si existe un efecto visual
        if (explosionEffect != null)
        {
            // detenemos y limpiamos sus particulas
            explosionEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }

    // prueba manual de la detonacion
    [ContextMenu("Detonar bomba")]
    public void TestDetonation()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // entonces detonamos la bomba
            Detonate();
        }
    }

    // prueba manual del reinicio
    [ContextMenu("Reiniciar bomba")]
    public void TestReset()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // entonces recuperamos la bomba
            ResetBomb();
        }
    }
}
