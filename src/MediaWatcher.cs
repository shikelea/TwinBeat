// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.Threading.Tasks;
using Windows.Media.Control;

namespace TwinBeat;

// Notifications are hints, not proof of a track boundary. Never request a
// track title, artist, artwork or playback control. No WinRT calls on the audio thread.
sealed class MediaWatcher(Action changed) : IDisposable
{
    readonly object gate = new();
    GlobalSystemMediaTransportControlsSessionManager? manager;
    GlobalSystemMediaTransportControlsSession? current;
    bool disposed;

    public async Task StartAsync()
    {
        try
        {
            var sessions = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            lock (gate)
            {
                if (disposed) return;
                manager = sessions;
                manager.CurrentSessionChanged += SessionChanged;
                Subscribe();
            }
        }
        catch (Exception) { Dispose(); } // Some systems disable media sessions.
    }

    void SessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args)
    {
        lock (gate)
        {
            if (disposed) return;
            try { Subscribe(); changed(); }
            catch (Exception) { Detach(); }
        }
    }

    void Subscribe()
    {
        Detach();
        current = manager?.GetCurrentSession();
        if (current != null) current.MediaPropertiesChanged += PropertiesChanged;
    }

    void PropertiesChanged(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args) => changed();

    void Detach()
    {
        try { if (current != null) current.MediaPropertiesChanged -= PropertiesChanged; }
        catch (Exception) { } // Session has already been disconnected.
        current = null;
    }

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            Detach();
            try { if (manager != null) manager.CurrentSessionChanged -= SessionChanged; }
            catch (Exception) { }
            manager = null;
        }
    }
}
