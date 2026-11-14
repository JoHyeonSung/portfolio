// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/Junglebeat/JB_Blue/Script/Coloring/ColoringOpenCV.cs
// 읽는 순서: 특징점 매칭 → RANSAC 호모그래피 → 원근 보정
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 94-220행
    public Texture2D UpdateTexture(Texture2D imgTexture, Texture2D tempTexture)
    {
        Mat srcImage1 = new Mat(tempTexture.height, tempTexture.width, CvType.CV_8UC4);
        Mat srcImage2 = new Mat(imgTexture.height, imgTexture.width, CvType.CV_8UC4);

        Utils.texture2DToMat(imgTexture, srcImage2);
        Utils.texture2DToMat(tempTexture, srcImage1);
        Mat srcImage1Gray = new Mat();
        Mat srcImage2Gray = new Mat();

        Imgproc.cvtColor(srcImage1, srcImage1Gray, Imgproc.COLOR_BGR2GRAY);
        // grap only the Y component.
        Core.extractChannel(srcImage1Gray, srcImage1Gray, 0);

        // blur the image to reduce high frequency noises.
        Imgproc.GaussianBlur(srcImage1Gray, srcImage1Gray, new Size(3, 3), 0);

        Imgproc.cvtColor(srcImage2, srcImage2Gray, Imgproc.COLOR_BGR2GRAY);
        // grap only the Y component.
        Core.extractChannel(srcImage2Gray, srcImage2Gray, 0);

        // blur the image to reduce high frequency noises.
        Imgproc.GaussianBlur(srcImage2Gray, srcImage2Gray, new Size(3, 3), 0);

        MatOfKeyPoint keyPoints1 = new MatOfKeyPoint();
        MatOfKeyPoint keyPoints2 = new MatOfKeyPoint();

        Mat descriptors1 = new Mat();
        Mat descriptors2 = new Mat();

        SIFT sift = SIFT.create();

        sift.detectAndCompute(srcImage1Gray, new Mat(), keyPoints1, descriptors1);
        sift.detectAndCompute(srcImage2Gray, new Mat(), keyPoints2, descriptors2);

        List<MatOfDMatch> matches = new List<MatOfDMatch>();
        BFMatcher matcher = new BFMatcher(BFMatcher.BRUTEFORCE_HAMMING);
        matcher.knnMatch(descriptors1, descriptors2, matches, 2);

        MatOfDMatch bestMatches = new MatOfDMatch();
        List<DMatch> tempBestMatches = new List<DMatch>();
        for (int i = 0; i < matches.Count; i++)
        {
            bool isAdd = false;
            DMatch[] matchArray = matches[i].toArray();
            for (int j = 0; j < matchArray.Length - 1; j++)
            {
                if (matchArray[j].distance < 0.7 * matchArray[j + 1].distance)
                {
                    isAdd = true;
                    tempBestMatches.Add(matchArray[j]);
                }
            }
        }

        if (tempBestMatches.Count < 4)
        {
            Debug.Log("이미지 인식 실패");
            return null;
        }

        bestMatches.fromList(tempBestMatches);
        Mat resultMat = new Mat();

        List<DMatch> matchList = bestMatches.toList();

        List<Point> obj = new List<Point>();
        List<Point> scene = new List<Point>();

        KeyPoint[] keyPointArray1 = keyPoints1.toArray();
        KeyPoint[] keyPointArray2 = keyPoints2.toArray();


        for (int i = 0; i < matchList.Count; i++)
        {
            obj.Add(keyPointArray1[matchList[i].queryIdx].pt);
            scene.Add(keyPointArray2[matchList[i].trainIdx].pt);
        }

        MatOfPoint2f objMatOfPoint2f = new MatOfPoint2f();
        objMatOfPoint2f.fromList(obj);

        MatOfPoint2f sceneOfPoint2f = new MatOfPoint2f();
        sceneOfPoint2f.fromList(scene);

        Mat H = Calib3d.findHomography(objMatOfPoint2f, sceneOfPoint2f, Calib3d.RANSAC);

        List<Point> objP = new List<Point>();
        objP.Add(new Point(0, 0));
        objP.Add(new Point(srcImage1Gray.cols(), 0));
        objP.Add(new Point(srcImage1Gray.cols(), srcImage1Gray.rows()));
        objP.Add(new Point(0, srcImage1Gray.rows()));

        MatOfPoint2f src = new MatOfPoint2f(objP.ToArray());
        MatOfPoint2f dst = new MatOfPoint2f();

        Core.perspectiveTransform(src, dst, H);

        List<Point> sceneP = dst.toList();
        if (isDebugMode)
        {
            Features2d.drawMatches(srcImage1Gray, keyPoints1, srcImage2Gray, keyPoints2, bestMatches, resultMat);
            Debug.Log(sceneP.Count);
            for (int i = 0; i < sceneP.Count; i++)
            {
                sceneP[i] += new Point(srcImage1Gray.cols(), 0);
            }
            Imgproc.line(resultMat, sceneP[0], sceneP[1], new Scalar(255, 0, 0, 255), 5);
            Imgproc.line(resultMat, sceneP[1], sceneP[2], new Scalar(255, 0, 0, 255), 5);
            Imgproc.line(resultMat, sceneP[2], sceneP[3], new Scalar(255, 0, 0, 255), 5);
            Imgproc.line(resultMat, sceneP[3], sceneP[0], new Scalar(255, 0, 0, 255), 5);
        }
        else
        {
            Mat drawMat = PerspectiveTransform(srcImage2, dst);
            drawMat.copyTo(resultMat);
            Imgproc.resize(resultMat, resultMat, new Size(tempTexture.width, tempTexture.height));
        }


        Texture2D texture = new Texture2D(resultMat.width(), resultMat.height(), TextureFormat.RGBA32, false);
        Utils.matToTexture2D(resultMat, texture);



        return texture;
    }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 222-256행
    private Mat PerspectiveTransform(Mat image, MatOfPoint2f corners)
    {
        if (corners.size().area() <= 0 || corners.rows() < 4)
            return image;

        Point[] pts = corners.toArray();
        Point tl = pts[0];
        Point tr = pts[1];
        Point br = pts[2];
        Point bl = pts[3];

        double widthA = Math.Sqrt((br.x - bl.x) * (br.x - bl.x) + (br.y - bl.y) * (br.y - bl.y));
        double widthB = Math.Sqrt((tr.x - tl.x) * (tr.x - tl.x) + (tr.y - tl.y) * (tr.y - tl.y));
        int maxWidth = Math.Max((int)widthA, (int)widthB);

        double heightA = Math.Sqrt((tr.x - br.x) * (tr.x - br.x) + (tr.y - br.y) * (tr.y - br.y));
        double heightB = Math.Sqrt((tl.x - bl.x) * (tl.x - bl.x) + (tl.y - bl.y) * (tl.y - bl.y));
        int maxHeight = Math.Max((int)heightA, (int)heightB);

        maxWidth = (maxWidth < 1) ? 1 : maxWidth;
        maxHeight = (maxHeight < 1) ? 1 : maxHeight;

        Mat src = new Mat();
        corners.convertTo(src, CvType.CV_32FC2);
        Mat dst = new Mat(4, 1, CvType.CV_32FC2);
        dst.put(0, 0, 0, 0, maxWidth - 1, 0, maxWidth - 1, maxHeight - 1, 0, maxHeight - 1);

        // compute and apply the perspective transformation matrix.
        Mat outputMat = new Mat(maxHeight, maxWidth, image.type(), new Scalar(0, 0, 0, 255));
        Mat perspectiveTransform = Imgproc.getPerspectiveTransform(src, dst);
        Imgproc.warpPerspective(image, outputMat, perspectiveTransform, new Size(outputMat.cols(), outputMat.rows()));

        // return the transformed image.
        return outputMat;
    }
