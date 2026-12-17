using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using Microsoft.Win32;

namespace MusicStore
{
    public partial class MainWindow : Window
    {
        private readonly List<Track> _allTracks = new();
        private readonly ListCollectionView _view;

        public MainWindow()
        {
            InitializeComponent();
            _view = new ListCollectionView(_allTracks);
            ((INotifyCollectionChanged)_view).CollectionChanged += View_CollectionChanged;
            DgTracks.ItemsSource = _view;
            UpdateStatus();
        }

        private void BtnLoad_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Excel (*.xls)|*.xls" };
            if (dialog.ShowDialog(this) != true)
                return;

            try
            {
                var tracks = ExcelReader.Read(dialog.FileName);
                _allTracks.Clear();
                _allTracks.AddRange(tracks);
                ResetFilter();
            }
            catch (InvalidDataException ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка в таблице", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, $"Не удалось открыть файл. Проверьте доступ к нему.\n{ex.Message}", "Ошибка загрузки");
            }
        }

        private void BtnFilter_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var filter = new TrackFilter(TxtName.Text, TxtCostMin.Text, TxtCostMax.Text,
                    TxtDurMin.Text, TxtDurMax.Text, TxtSizeMin.Text, TxtSizeMax.Text);
                _view.Filter = item => filter.Matches((Track)item);
                TxtFilterError.Text = "";
            }
            catch (FormatException ex)
            {
                TxtFilterError.Text = ex.Message;
            }
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            ResetFilter();
        }

        private void ResetFilter()
        {
            TxtName.Clear();
            TxtCostMin.Clear();
            TxtCostMax.Clear();
            TxtDurMin.Clear();
            TxtDurMax.Clear();
            TxtSizeMin.Clear();
            TxtSizeMax.Clear();
            TxtFilterError.Text = "";
            _view.Filter = null;
        }

        private void View_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            int number = 1;
            foreach (Track track in _view)
                track.Number = number++;

            UpdateStatus();
        }

        private void TrackCheckBox_Click(object sender, RoutedEventArgs e)
        {
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            int selected = _allTracks.Count(t => t.IsSelected);
            int visibleSelected = _view.Cast<Track>().Count(t => t.IsSelected);
            int hidden = selected - visibleSelected;
            TxtInfo.Text = $"Показано: {_view.Count} из {_allTracks.Count}   |   В счёте: {selected}";
            if (hidden > 0)
                TxtInfo.Text += $" (скрыто фильтром: {hidden})";

            BtnInvoice.IsEnabled = selected > 0;
            BtnDelete.IsEnabled = visibleSelected > 0;
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var selected = _view.Cast<Track>().Where(t => t.IsSelected).ToHashSet();
            if (selected.Count == 0)
                return;

            var answer = MessageBox.Show(this,
                $"Удалить отмеченные треки из каталога? Количество: {selected.Count}.\n" +
                "Скрытые фильтром треки и исходный Excel-файл останутся без изменений.",
                "Удаление треков", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);

            if (answer == MessageBoxResult.Yes)
                DeleteTracks(selected);
        }

        private void DeleteTracks(HashSet<Track> selected)
        {
            _allTracks.RemoveAll(selected.Contains);
            _view.Refresh();
        }

        private void BtnInvoice_Click(object sender, RoutedEventArgs e)
        {
            var selected = _allTracks.Where(t => t.IsSelected).ToList();
            if (selected.Count == 0)
                return;

            var dialog = new SaveFileDialog
            {
                Filter = "Word (*.docx)|*.docx",
                FileName = $"Счёт_{DateTime.Now:yyyyMMdd_HHmmss}.docx"
            };

            if (dialog.ShowDialog(this) != true)
                return;

            try
            {
                double total = InvoiceGenerator.Generate(selected, dialog.FileName);
                MessageBox.Show(this, $"Счёт сформирован!\nТреков: {selected.Count}\nСумма: {total:F2} руб.", "Готово");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Не удалось сохранить счёт.\n{ex.Message}", "Ошибка");
            }
        }
    }
}
