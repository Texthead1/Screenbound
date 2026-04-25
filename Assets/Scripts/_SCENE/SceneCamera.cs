using UnityEngine;

public class SceneCamera : MonoBehaviour
{
    [SerializeField]
    private int zIndex;

    void Update()
    {
        transform.position = new Vector3(Screen.width / 2, Screen.height / 2, -zIndex);      
    }
}