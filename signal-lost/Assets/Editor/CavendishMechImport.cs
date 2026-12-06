using UnityEditor;

namespace SignalLost.Editor
{
    /// <summary>
    /// Import settings for the Wasteland mech's model (tools/blender/cavendish_mech.py): rigid parts on named pivots,
    /// no animation, cameras, lights or colliders. MechModel straightens the pivots when it builds the mech, so their
    /// axes are the mech's own for the code that animates them (CavendishMech).
    /// </summary>
    internal sealed class CavendishMechImport : AssetPostprocessor
    {
        public const string ModelPath = "Assets/Prefabs/Enviornment objects/Wasteland/Models/CavendishMech.fbx";

        private void OnPreprocessModel()
        {
            if (assetPath != ModelPath) return;
            var importer = (ModelImporter)assetImporter;
            importer.bakeAxisConversion = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.addCollider = false;
            importer.isReadable = false;
        }
    }
}
