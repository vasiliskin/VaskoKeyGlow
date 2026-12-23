    private void OpenSettings()
    {
        using var form = new SettingsForm(_settings, () => _overlay.ApplySettings());
        if (form.ShowDialog() == DialogResult.OK) _settings.Save();
        _overlay.ApplySettings(); // на случай отката после «Отмены»
    }