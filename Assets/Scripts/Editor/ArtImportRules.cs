using UnityEditor;

namespace LostZone.EditorTools
{
    /// <summary>
    /// 그래픽 에셋을 넣으면 폴더에 맞게 가져오기 설정을 정한다. 처음 가져올 때만 적용하므로, 인스펙터에서 바꾼 값은 유지된다.
    /// - Art/Models/Characters 아래 모델: 휴머노이드 뼈대(유니티 애니메이션 리타깃 가능)
    /// - Art/Models 아래 나머지 모델: 뼈대 없음(Generic), 카메라와 조명 제외
    /// - Art/Sprites 아래 이미지: 스프라이트
    /// </summary>
    public class ArtImportRules : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Art/Models/") || !assetImporter.importSettingsMissing) return;
            var m = (ModelImporter)assetImporter;
            m.importCameras = false;
            m.importLights = false;
            m.animationType = assetPath.StartsWith("Assets/Art/Models/Characters/") ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/Sprites/") || !assetImporter.importSettingsMissing) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = SpriteImportMode.Single;
            t.mipmapEnabled = false;
        }
    }
}
