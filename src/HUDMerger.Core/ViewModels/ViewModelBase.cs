using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace HUDMerger.Core.ViewModels;

public abstract class ViewModelBase : ObservableObject, IDisposable
{
	private bool _disposed;

	public void Dispose()
	{
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	protected virtual void Dispose(bool disposing)
	{
		if (_disposed)
		{
			return;
		}

		if (disposing)
		{
		}

		_disposed = true;
	}
}
