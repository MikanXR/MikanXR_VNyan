using System;
using System.IO;
using System.Reflection;
using MikanXR.Unity;
using UnityEngine;

namespace MikanXR.VNyan
{
	// Marks VNyan's avatar for the client's avatar recorder. VNyan replaces the avatar object
	// when the user loads another model and announces nothing, so the object is read every
	// frame. The MikanRecordableAvatar goes on the object VNyan hands out, which is the root
	// UniVRM built for the model: the transforms under it are the model's glTF nodes, and VNyan
	// keeps its own rigs beside it, not under it.
	//
	// The model file is VNyan's own record of the avatar it loaded, UiManager.CurrentAvatarFilePath.
	// VNyanInterface does not expose it, so it is read through reflection, by its public name.
	// VNyan writes the path when a load starts and swaps the object when the load ends, so the
	// path is read once, when an object appears, and a path that changes under a standing object
	// belongs to the object that follows it.
	public class MikanVNyanAvatarBinder : MonoBehaviour
	{
		private const string k_uiManagerTypeName = "UiManager, Assembly-CSharp";
		private const string k_getInstanceMethodName = "getInstance";
		private const string k_avatarFilePathPropertyName = "CurrentAvatarFilePath";
		private const string k_recordableModelExtension = ".vrm";

		private GameObject _avatarObject;
		private MikanRecordableAvatar _recordable;
		private string _avatarFilePath = "";

		private bool _pathSourceSearched;
		private MethodInfo _getUiManager;
		private PropertyInfo _avatarFilePathProperty;

		public MikanRecordableAvatar Recordable => _recordable;
		// The file VNyan loaded the bound avatar from, or empty when VNyan does not say
		public string AvatarFilePath => _avatarFilePath;

		private void Update()
		{
			GameObject avatarObject = ReadAvatarObject();
			if (avatarObject != _avatarObject)
			{
				Bind(avatarObject);
			}
		}

		private void OnDestroy()
		{
			if (_recordable != null)
			{
				Destroy(_recordable);
			}
		}

		private static GameObject ReadAvatarObject()
		{
			VNyanInterface.IAvatarInterface avatar = VNyanInterface.VNyanInterface.VNyanAvatar;

			return avatar != null ? avatar.getAvatarObject() as GameObject : null;
		}

		private void Bind(GameObject avatarObject)
		{
			if (_recordable != null)
			{
				Destroy(_recordable);
			}

			_avatarObject = avatarObject;
			_recordable = null;
			_avatarFilePath = "";

			if (avatarObject == null)
			{
				Debug.Log("[MikanXR] VNyan has no avatar, so none records");
				return;
			}

			_avatarFilePath = ReadAvatarFilePath();
			bool isRecordableModel = string.Equals(Path.GetExtension(_avatarFilePath), k_recordableModelExtension, StringComparison.OrdinalIgnoreCase);

			_recordable = avatarObject.GetComponent<MikanRecordableAvatar>();
			if (_recordable == null)
			{
				_recordable = avatarObject.AddComponent<MikanRecordableAvatar>();
			}

			// An empty name takes the GameObject's, which UniVRM names the same for every model
			_recordable.AvatarName = Path.GetFileNameWithoutExtension(_avatarFilePath);
			_recordable.ModelPath = isRecordableModel ? _avatarFilePath : "";

			if (isRecordableModel)
			{
				Debug.Log($"[MikanXR] recording avatar bound to {avatarObject.name}, loaded from {_avatarFilePath}");
			}
			else if (string.IsNullOrEmpty(_avatarFilePath))
			{
				Debug.LogWarning($"[MikanXR] recording avatar bound to {avatarObject.name}. VNyan names no file for it, so it records with no model");
			}
			else
			{
				Debug.LogWarning($"[MikanXR] recording avatar bound to {avatarObject.name}. {_avatarFilePath} is not a VRM file, so it records with no model");
			}
		}

		private string ReadAvatarFilePath()
		{
			if (!_pathSourceSearched)
			{
				_pathSourceSearched = true;
				FindPathSource();
			}

			if (_avatarFilePathProperty == null)
			{
				return "";
			}

			try
			{
				object uiManager = _getUiManager.Invoke(null, null);

				return uiManager != null ? (_avatarFilePathProperty.GetValue(uiManager) as string ?? "") : "";
			}
			catch (Exception e)
			{
				Debug.LogWarning($"[MikanXR] reading VNyan's avatar file path failed: {e.Message}");
				return "";
			}
		}

		private void FindPathSource()
		{
			Type uiManagerType = Type.GetType(k_uiManagerTypeName);
			MethodInfo getUiManager = uiManagerType?.GetMethod(k_getInstanceMethodName, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
			PropertyInfo avatarFilePath = uiManagerType?.GetProperty(k_avatarFilePathPropertyName, BindingFlags.Public | BindingFlags.Instance);

			if (getUiManager == null || avatarFilePath == null || avatarFilePath.PropertyType != typeof(string) || !avatarFilePath.CanRead)
			{
				Debug.LogWarning("[MikanXR] this VNyan does not expose the loaded avatar's file path, so avatars record with no model");
				return;
			}

			_getUiManager = getUiManager;
			_avatarFilePathProperty = avatarFilePath;
		}
	}
}
