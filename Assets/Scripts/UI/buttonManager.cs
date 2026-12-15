using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Constants;
public class buttonManager : MonoBehaviour
{
    public void OnClicked()
    {
        _event.NewCastSpawning(gameObject.name);
    }
}
