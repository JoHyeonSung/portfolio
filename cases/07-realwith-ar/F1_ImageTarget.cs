// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/Junglebeat/JB_Blue/Script/Coloring/ImageTarget.cs
// 읽는 순서: 마커 이벤트 → 위치·회전 기준 → 추적 상태에 따른 표시
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 29-86행
    private void OnTrackedImageChange(ARTrackedImagesChangedEventArgs eventArgs)
    {
        if (arManager.arCoachMark.gameObject.activeSelf)
            return;

        if (arManager.isView)
            return;

        if (arManager.isWaitingPlay)
            return;
            
        ARTrackedImage trackedImage = null;

        for (int i = 0; i < eventArgs.added.Count; i++)
        {
            trackedImage = eventArgs.added[i];

            string imgName = trackedImage.referenceImage.name;

            if (imgName == markerName)
            {
                arContent.transform.SetParent(trackedImage.transform);
                arContent.transform.localPosition = Vector3.zero;
                arContent.transform.localRotation = Quaternion.identity;
                arContent.SetActive(true);
                //coloringScript.StartCV();
                Debug.Log("Add : " + markerName);
            }
        }

        for (int i = 0; i < eventArgs.updated.Count; i++)
        {
            trackedImage = eventArgs.updated[i];

            string imgName = trackedImage.referenceImage.name;
            if (imgName == markerName)
            {
                if (trackedImage.trackingState == TrackingState.Tracking)
                {
                    arContent.SetActive(true);
                }
                else
                {
                    arContent.SetActive(false);
                }
            }
        }

        for (int i = 0; i < eventArgs.removed.Count; i++)
        {
            trackedImage = eventArgs.removed[i];
            Debug.Log("Remove : " + eventArgs.removed[i].referenceImage.name);
            if (trackedImage.referenceImage.name == markerName)
            {
                arContent.SetActive(false);
            }
        }
    }
