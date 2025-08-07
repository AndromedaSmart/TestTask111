using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using CarDealerSales.Models;
using CarDealerSales.Services;
using System.Windows.Input;
using ClosedXML.Excel;
using Microsoft.Win32;
using System;
using System.Windows.Controls;

namespace CarDealerSales.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _dbService;

        public ObservableCollection<ModelSales> FilteredSales { get; set; }
        public ObservableCollection<string> Models { get; set; }
        public ObservableCollection<int> Years { get; set; }

        private string _selectedModel;
        public string SelectedModel
        {
            get => _selectedModel;
            set
            {
                if (_selectedModel != value)
                {
                    _selectedModel = value;
                    OnPropertyChanged(nameof(SelectedModel));
                    LoadSales();
                }
            }
        }

        private int _selectedYear;
        public int SelectedYear
        {
            get => _selectedYear;
            set
            {
                if (_selectedYear != value)
                {
                    _selectedYear = value;
                    OnPropertyChanged(nameof(SelectedYear));
                    LoadSales();
                }
            }
        }

        public ICommand ExportToExcelCommand { get; }

        public MainViewModel()
        {
            _dbService = new DatabaseService();
            Models = new ObservableCollection<string>(_dbService.GetModels());
            Years = new ObservableCollection<int>(_dbService.GetYears());
            if (Years.Count > 0)
                SelectedYear = Years.Max();
            FilteredSales = new ObservableCollection<ModelSales>();
            LoadSales();
        }

        private void LoadSales()
        {
            FilteredSales.Clear();
            if (SelectedYear == 0) return;
            var sales = _dbService.GetSalesByYear(SelectedYear, string.IsNullOrEmpty(SelectedModel) ? null : SelectedModel);
            foreach (var s in sales)
                FilteredSales.Add(new ModelSales { ModelName = s.ModelName, TotalSales = s.TotalSales });
            OnPropertyChanged(nameof(FilteredSales));
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Predicate<object> _canExecute;

        public RelayCommand(Action<object> execute, Predicate<object> canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute == null || _canExecute(parameter);
        public void Execute(object parameter) => _execute(parameter);
        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
    }
} 