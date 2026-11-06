using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AssetKits.ParticleImage;
using UnityEngine;
using UnityEngine.Events;

namespace Shorts
{
    public enum EUIEffectType
    {
        Coin,
        Heart,
        Ticket,
        None,
    }
    public class UIEffectController : MonoBehaviour
    {

        public void PlayParticleEffect(EUIEffectType effectType, RectTransform targetRect, Transform attractor,
           UnityAction anyFinished, UnityAction firstFinished, UnityAction lastFinished)
        {
            var particle = GetParticle(effectType, targetRect, attractor, anyFinished, firstFinished, lastFinished);

            PlayParticle(effectType, particle, attractor);
        }

        public void PlayParticleEffect(EUIEffectType effectType, RectTransform targetRect, Transform attractor,
           UnityAction anyFinished, UnityAction firstFinished, UnityAction lastFinished, float perSecond)
        {
            var particle = GetParticle(effectType, targetRect, attractor, anyFinished, firstFinished, lastFinished);
            particle.rateOverTime = perSecond;
            PlayParticle(effectType, particle, attractor);
        }

        private ParticleImage GetParticle(EUIEffectType effectType, RectTransform targetRect, Transform attractor,
     UnityAction anyFinished, UnityAction firstFinished, UnityAction lastFinished)
        {
            var prefab = ObjectManager.Instance.objectPoolTargets.prefabList.FirstOrDefault(x => x.name == effectType.ToString());
            ParticleImage particleImage = ObjectManager.Instance.GetObject<ParticleImage>(effectType.ToString());

            if (particleImage.isPlaying)
            {
                particleImage.Stop();
            }

            particleImage.gameObject.SetActive(false);

            // Transform 설정
            particleImage.transform.SetParent(transform);
            particleImage.transform.localScale = prefab.transform.localScale;
            particleImage.transform.localRotation = Quaternion.identity;

            // 위치 설정
            if (targetRect != null)
            {
                Vector2 localPos = particleImage.rectTransform.parent.InverseTransformPoint(targetRect.position);
                particleImage.rectTransform.anchoredPosition = localPos;
            }
            else
            {
                particleImage.rectTransform.anchoredPosition = Vector2.zero;
            }

            // Attractor 설정
            particleImage.attractorTarget = attractor;

            // 이벤트 리스너 설정
            particleImage.onAnyParticleFinished.RemoveAllListeners();
            particleImage.onFirstParticleFinished.RemoveAllListeners();
            particleImage.onLastParticleFinished.RemoveAllListeners();

            if (anyFinished != null)
                particleImage.onAnyParticleFinished.AddListener(anyFinished);
            if (firstFinished != null)
                particleImage.onFirstParticleFinished.AddListener(firstFinished);
            if (lastFinished != null)
                particleImage.onLastParticleFinished.AddListener(lastFinished);

            particleImage.gameObject.SetActive(true);

            return particleImage;
        }

        private void PlayParticle(EUIEffectType effectType, ParticleImage particle, Transform attractor)
        {
  
            particle.Play();
            if(particle.attractorEnabled == true && particle.attractorTarget == null && attractor != null)
            {
                particle.attractorTarget = attractor;
            }
            ObjectManager.Instance.PushObject(effectType.ToString(), particle.gameObject, 2.0f);
        }
    }

}