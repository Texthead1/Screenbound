using System.Collections.Generic;
using PimDeWitte.UnityMainThreadDispatcher;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityRawInput;

public class ButtonData
{
    public string Name { get; set; }
    public UnityEngine.Events.UnityAction Action { get; set; }

    public ButtonData(string name, UnityEngine.Events.UnityAction action)
    {
        Name = name;
        Action = action;
    }
}

public class MenuStrip : MonoBehaviour
{
    internal List<ButtonData> buttons = new List<ButtonData>();

    [SerializeField]
    private Vector2Int padding = new Vector2Int(20, 20);

    [SerializeField]
    private int buttonSpacing, yOffset;

    private void Start()
    {
        Button buttonPrefab = Resources.Load<Button>("UI/ListButton");
        Vector2 buttonSize = buttonPrefab.GetComponent<RectTransform>().sizeDelta;
        int i = 0;
        foreach (var button in buttons)
        {
            Button button1 = Instantiate(buttonPrefab, gameObject.transform);
            button1.transform.position = new Vector3(button1.transform.position.x, button1.transform.position.y - (i * buttonSize.y) - padding.y - (i * buttonSpacing) - yOffset, button1.transform.position.z);
            button1.name = button.Name;
            button1.GetComponentInChildren<Text>().text = button.Name;
            button1.onClick.AddListener(button.Action);
            i++;
        }
        gameObject.GetComponent<RectTransform>().sizeDelta = new Vector2(buttonSize.x + padding.x * 2, (i * buttonSize.y) + (padding.y * 2) + (i - 1) * buttonSpacing + yOffset);
    }

    private void OnEnable()
    {
        RawInput.OnKeyDown += OnKeyPress;
    }

    private void OnDisable()
    {
        RawInput.OnKeyDown -= OnKeyPress;
    }

    private void OnKeyPress(RawKey key)
    {
        if (key == RawKey.LeftButton || key == RawKey.RightButton)
        {
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                PointerEventData pointer = new PointerEventData(EventSystem.current)
                {
                    position = Input.mousePosition
                };

                List<RaycastResult> raycastResults = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, raycastResults);

                foreach (var go in raycastResults)
                {
                    if (go.gameObject == gameObject)
                        return;
                }
                gameObject.SetActive(false);  
            });
        }
    }

    public void Show()
    {
        gameObject.SetActive(true);
        transform.position = new Vector3(Input.mousePosition.x, Input.mousePosition.y, transform.position.z);
    }
}