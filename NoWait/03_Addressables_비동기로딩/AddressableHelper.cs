using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.U2D;

public class AddressablesHelper : MonoBehaviour
{
    public static async Task<AsyncOperationHandle<GameObject>> LoadGameObjectReferenceAsync(AssetReferenceGameObject assetReference)
    {
        var handle = assetReference.LoadAssetAsync();
        await handle.Task;

        if (handle.Status != AsyncOperationStatus.Succeeded)
        {
            dcUtil.LogError($"Failed to load sprite: {assetReference.SubObjectName}");
        }

        return handle;
    }

    public static async Task<AsyncOperationHandle<Sprite>> LoadSpriteAsync(string spriteName)
    {
        var handle = Addressables.LoadAssetAsync<Sprite>(spriteName);
        await handle.Task;

        if (handle.Status != AsyncOperationStatus.Succeeded)
        {
            dcUtil.LogError($"Failed to load sprite: {spriteName}");
        }

        return handle;
    }

    public static async Task<Sprite> LoadSpriteAsync(string atlasKey, string spriteName)
    {
        var handle = Addressables.LoadAssetAsync<SpriteAtlas>(atlasKey);
        await handle.Task;

        if (handle.Status == AsyncOperationStatus.Succeeded)
        {
            SpriteAtlas atlas = handle.Result;
            Sprite sprite = atlas.GetSprite(spriteName);
            return sprite;
        }
        else
        {
            dcUtil.LogError($"Failed to load atlas: {atlasKey}");
            return null;
        }
    }

    public static async Task<AsyncOperationHandle<SpriteAtlas>> LoadSpriteAtlasAsync(string atlasKey)
    {
        var handle = Addressables.LoadAssetAsync<SpriteAtlas>(atlasKey);
        await handle.Task;

        if (handle.Status == AsyncOperationStatus.Succeeded)
        {
            dcUtil.Log($"Success to load atlas: {atlasKey}");
        }
        else
        {
            dcUtil.LogError($"Failed to load atlas: {atlasKey}");
        }

        return handle;
    }
}
