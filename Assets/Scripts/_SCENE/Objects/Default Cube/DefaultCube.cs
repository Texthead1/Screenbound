using PimDeWitte.UnityMainThreadDispatcher;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityRawInput;

public class DefaultCube : ScreenObject
{    
    [SerializeField]
    private Vector3 rotateSpeed;

    private void Update()
    {
        transform.Rotate(rotateSpeed.x * Time.deltaTime, rotateSpeed.y * Time.deltaTime, rotateSpeed.z * Time.deltaTime);
    }

    private void OnEnable()
    {
        RawInput.OnKeyUp += OnKeyPress;
        SetScreenPosition(Screen.width / 2, Screen.height / 2, zIndex);
        transform.SetParent(GameObject.Find("Canvas").transform, true);
    }

    private void OnDisable()
    {
        RawInput.OnKeyUp -= OnKeyPress;
    }

    private void OnKeyPress(RawKey key)
    {
        if (key == RawKey.LeftButton)
        {
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                PointerEventData pointer = new PointerEventData(EventSystem.current);
                pointer.position = Input.mousePosition;

                if (EventSystem.current.IsPointerOverGameObject())
                    return;
                    
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

                if (Physics.Raycast(ray, out RaycastHit hit, 100000) && (hit.transform.gameObject == gameObject))
                    ScreenManager.Instance.ContextMenu.GetComponent<ContextMenu>().Show();
            });
 
        }
    }
}
