using System;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    // The preview field used to be a fixed eight-item enum. Show the same IDs
    // and labels as the catalogue, including variants added after scene creation.
    [CustomEditor(typeof(ConvoyLayerPreview))]
    internal sealed class ConvoyRigInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var gear=ConvoyLibrary.Gear;
            var rig=(ConvoyLayerPreview)target;
            var mission=UnityEngine.Object.FindFirstObjectByType<FarmMission>();
            bool inMission=mission && mission.rig==rig;
            if(inMission && !Application.isPlaying)
                EditorGUILayout.LabelField("开局武器",gear.weapons[gear.WeaponIndex(gear.startWeapon)].label);
            else
            {
                var field=serializedObject.FindProperty("weapon");
                var names=Array.ConvertAll(gear.weapons,w=>w.label+"    /    "+w.id);
                int index=EditorGUILayout.Popup("预览武器",gear.Limit(5,field.intValue),names);
                if(index!=field.intValue)
                {
                    if(inMission && mission.isActiveAndEnabled && mission.didStart) mission.Wear(5,index);
                    else field.intValue=index;
                }
            }
            if(GUILayout.Button("打开武器配置")) GearEditor.Open();
            DrawPropertiesExcluding(serializedObject,"weapon");
            serializedObject.ApplyModifiedProperties();
        }
    }
}
