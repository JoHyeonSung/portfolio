using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Shorts;
using UnityEngine;

public class PromotionInterstitial : GameBase
{
    async Task Start() {
        await Task.Delay(1000);

        MainController.Instance.HideInterstitialPage(this);
    }
}
