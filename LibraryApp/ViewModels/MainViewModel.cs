using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;
using LibraryApp.Models;

namespace LibraryApp.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private ObservableCollection<Book> _books;
        private Book _selectedBook;
        private string _newTitle;
        private string _newAuthor;
        private int _newYear;
        private string _newGenre;
        private string _newIsbn;
        private bool _newIsRead;
        private int _newRating;
        private string _searchText;
        private string _sortColumn;
        private bool _sortAscending = true;
        private bool _isGroupedByGenre;

        // Конструктор
        public MainViewModel()
        {
            Books = new ObservableCollection<Book>();
            LoadSampleData();

            // Инициализация команд
            AddBookCommand = new RelayCommand(AddBook, CanAddBook);
            RemoveBookCommand = new RelayCommand(RemoveBook, CanRemoveBook);
            EditBookCommand = new RelayCommand(EditBook, CanEditBook);
            ClearFieldsCommand = new RelayCommand(ClearFields);
            SaveToJsonCommand = new RelayCommand(SaveToJson);
            LoadFromJsonCommand = new RelayCommand(LoadFromJson);
            ExportToTextCommand = new RelayCommand(ExportToText);
            SortCommand = new RelayCommand(Sort);
            GroupByGenreCommand = new RelayCommand(ToggleGroupByGenre);
        }

        // Коллекция книг
        public ObservableCollection<Book> Books
        {
            get => _books;
            set
            {
                _books = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(BooksCount));
                OnPropertyChanged(nameof(GenreStatistics));
            }
        }

        // Выбранная книга
        public Book SelectedBook
        {
            get => _selectedBook;
            set
            {
                _selectedBook = value;
                OnPropertyChanged();

                if (_selectedBook != null)
                {
                    NewTitle = _selectedBook.Title;
                    NewAuthor = _selectedBook.Author;
                    NewYear = _selectedBook.Year;
                    NewGenre = _selectedBook.Genre;
                    NewIsbn = _selectedBook.ISBN;
                    NewIsRead = _selectedBook.IsRead;
                    NewRating = _selectedBook.Rating;
                }
            }
        }

        // Свойства для новой книги
        public string NewTitle
        {
            get => _newTitle;
            set
            {
                _newTitle = value;
                OnPropertyChanged();
            }
        }

        public string NewAuthor
        {
            get => _newAuthor;
            set
            {
                _newAuthor = value;
                OnPropertyChanged();
            }
        }

        public int NewYear
        {
            get => _newYear;
            set
            {
                _newYear = value;
                OnPropertyChanged();
            }
        }

        public string NewGenre
        {
            get => _newGenre;
            set
            {
                _newGenre = value;
                OnPropertyChanged();
            }
        }

        public string NewIsbn
        {
            get => _newIsbn;
            set
            {
                _newIsbn = value;
                OnPropertyChanged();
            }
        }

        public bool NewIsRead
        {
            get => _newIsRead;
            set
            {
                _newIsRead = value;
                OnPropertyChanged();
            }
        }

        public int NewRating
        {
            get => _newRating;
            set
            {
                if (value >= 1 && value <= 5)
                {
                    _newRating = value;
                    OnPropertyChanged();
                }
            }
        }

        // Поиск
        
        private ICollectionView _filteredBooks;
        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged(nameof(SearchText));
                // УБИРАЕМ ЭТУ СТРОКУ: OnPropertyChanged(nameof(FilteredBooks));
                // FilteredBooks обновится сам через getter
            }
        }
        
        // Количество книг
        public int BooksCount => Books?.Count ?? 0;

        // Фильтрованная коллекция для поиска
        // Фильтрованная коллекция для поиска
        
        public ICollectionView FilteredBooks
        {
            get
            {
                if (_filteredBooks == null)
                {
                    _filteredBooks = CollectionViewSource.GetDefaultView(Books);
                }

                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    _filteredBooks.Filter = item =>
                    {
                        var book = item as Book;
                        if (book == null) return false;

                        return book.Title.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                               book.Author.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                               book.Genre.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                               (book.ISBN != null && book.ISBN.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0);
                    };
                }
                else
                {
                    _filteredBooks.Filter = null;
                }

                return _filteredBooks;
            }
        }

        // Статистика по жанрам
        public string GenreStatistics
        {
            get
            {
                if (Books == null || Books.Count == 0)
                    return "Нет книг";

                var genres = Books.GroupBy(b => b.Genre)
                                  .Select(g => $"{g.Key}: {g.Count()} книг")
                                  .ToList();

                return string.Join(" | ", genres);
            }
        }

        // Команды
        public ICommand AddBookCommand { get; }
        public ICommand RemoveBookCommand { get; }
        public ICommand EditBookCommand { get; }
        public ICommand ClearFieldsCommand { get; }
        public ICommand SaveToJsonCommand { get; }
        public ICommand LoadFromJsonCommand { get; }
        public ICommand ExportToTextCommand { get; }
        public ICommand SortCommand { get; }
        public ICommand GroupByGenreCommand { get; }

        // Группировка по жанрам
        private void ToggleGroupByGenre(object parameter)
        {
            _isGroupedByGenre = !_isGroupedByGenre;

            var view = CollectionViewSource.GetDefaultView(Books);
            view.GroupDescriptions.Clear();

            if (_isGroupedByGenre)
            {
                view.GroupDescriptions.Add(new PropertyGroupDescription("Genre"));
            }
        }

        // Сортировка
        private void Sort(object parameter)
        {
            string column = parameter as string;

            if (_sortColumn == column)
            {
                _sortAscending = !_sortAscending;
            }
            else
            {
                _sortColumn = column;
                _sortAscending = true;
            }

            var view = CollectionViewSource.GetDefaultView(Books);
            view.SortDescriptions.Clear();

            switch (column)
            {
                case "Title":
                    view.SortDescriptions.Add(new SortDescription("Title",
                        _sortAscending ? ListSortDirection.Ascending : ListSortDirection.Descending));
                    break;
                case "Author":
                    view.SortDescriptions.Add(new SortDescription("Author",
                        _sortAscending ? ListSortDirection.Ascending : ListSortDirection.Descending));
                    break;
                case "Year":
                    view.SortDescriptions.Add(new SortDescription("Year",
                        _sortAscending ? ListSortDirection.Ascending : ListSortDirection.Descending));
                    break;
                case "Genre":
                    view.SortDescriptions.Add(new SortDescription("Genre",
                        _sortAscending ? ListSortDirection.Ascending : ListSortDirection.Descending));
                    break;
            }
        }

        // Добавление книги
        private void AddBook(object parameter)
        {
            var newBook = new Book
            {
                Title = NewTitle,
                Author = NewAuthor,
                Year = NewYear,
                Genre = NewGenre,
                ISBN = NewIsbn,
                IsRead = NewIsRead,
                Rating = NewRating
            };

            Books.Add(newBook);
            ClearFields(null);
            OnPropertyChanged(nameof(GenreStatistics));

            MessageBox.Show("Книга добавлена!", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private bool CanAddBook(object parameter)
        {
            return !string.IsNullOrWhiteSpace(NewTitle) &&
                   !string.IsNullOrWhiteSpace(NewAuthor) &&
                   NewYear > 0 &&
                   !string.IsNullOrWhiteSpace(NewGenre);
        }

        // Удаление книги
        private void RemoveBook(object parameter)
        {
            if (SelectedBook != null)
            {
                var result = MessageBox.Show(
                    $"Удалить книгу '{SelectedBook.Title}'?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    Books.Remove(SelectedBook);
                    ClearFields(null);
                    OnPropertyChanged(nameof(GenreStatistics));
                }
            }
        }

        private bool CanRemoveBook(object parameter)
        {
            return SelectedBook != null;
        }

        // Редактирование книги
        private void EditBook(object parameter)
        {
            if (SelectedBook != null)
            {
                SelectedBook.Title = NewTitle;
                SelectedBook.Author = NewAuthor;
                SelectedBook.Year = NewYear;
                SelectedBook.Genre = NewGenre;
                SelectedBook.ISBN = NewIsbn;
                SelectedBook.IsRead = NewIsRead;
                SelectedBook.Rating = NewRating;

                var view = CollectionViewSource.GetDefaultView(Books);
                view.Refresh();

                MessageBox.Show("Книга обновлена!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                OnPropertyChanged(nameof(GenreStatistics));
            }
        }

        private bool CanEditBook(object parameter)
        {
            return SelectedBook != null &&
                   !string.IsNullOrWhiteSpace(NewTitle) &&
                   !string.IsNullOrWhiteSpace(NewAuthor) &&
                   NewYear > 0 &&
                   !string.IsNullOrWhiteSpace(NewGenre);
        }

        // Очистка полей
        private void ClearFields(object parameter)
        {
            NewTitle = string.Empty;
            NewAuthor = string.Empty;
            NewYear = DateTime.Now.Year;
            NewGenre = string.Empty;
            NewIsbn = string.Empty;
            NewIsRead = false;
            NewRating = 3;
            SelectedBook = null;
        }

        // Сохранение в JSON
        private void SaveToJson(object parameter)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "json",
                FileName = "library.json"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var options = new JsonSerializerOptions { WriteIndented = true };
                    var json = JsonSerializer.Serialize(Books, options);
                    File.WriteAllText(dialog.FileName, json);

                    MessageBox.Show($"Библиотека сохранена в файл:\n{dialog.FileName}",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при сохранении: {ex.Message}",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Загрузка из JSON
        private void LoadFromJson(object parameter)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "json"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var json = File.ReadAllText(dialog.FileName);
                    var books = JsonSerializer.Deserialize<ObservableCollection<Book>>(json);

                    Books.Clear();
                    foreach (var book in books)
                    {
                        Books.Add(book);
                    }

                    OnPropertyChanged(nameof(GenreStatistics));

                    MessageBox.Show($"Библиотека загружена из файла:\n{dialog.FileName}",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при загрузке: {ex.Message}",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Экспорт в текстовый файл
        private void ExportToText(object parameter)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                DefaultExt = "txt",
                FileName = "library_export.txt"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var writer = new StreamWriter(dialog.FileName))
                    {
                        writer.WriteLine("=" + new string('=', 70) + "=");
                        writer.WriteLine($"{"БИБЛИОТЕКА КНИГ",42}");
                        writer.WriteLine("=" + new string('=', 70) + "=");
                        writer.WriteLine($"Дата экспорта: {DateTime.Now:dd.MM.yyyy HH:mm}");
                        writer.WriteLine($"Всего книг: {Books.Count}");
                        writer.WriteLine("=" + new string('=', 70) + "=");
                        writer.WriteLine();

                        foreach (var book in Books.OrderBy(b => b.Title))
                        {
                            writer.WriteLine($"Название: {book.Title}");
                            writer.WriteLine($"Автор: {book.Author}");
                            writer.WriteLine($"Год: {book.Year} | Жанр: {book.Genre}");
                            writer.WriteLine($"ISBN: {book.ISBN ?? "не указан"}");
                            writer.WriteLine($"Статус: {(book.IsRead ? "Прочитана ✓" : "Не прочитана")} | Рейтинг: {new string('★', book.Rating)}{new string('☆', 5 - book.Rating)}");
                            writer.WriteLine(new string('-', 70));
                        }

                        writer.WriteLine();
                        writer.WriteLine("=" + new string('=', 70) + "=");
                        writer.WriteLine("СТАТИСТИКА");
                        writer.WriteLine("=" + new string('=', 70) + "=");

                        var genres = Books.GroupBy(b => b.Genre)
                                         .Select(g => new { Genre = g.Key, Count = g.Count() });

                        foreach (var genre in genres)
                        {
                            writer.WriteLine($"{genre.Genre}: {genre.Count} книг");
                        }

                        writer.WriteLine($"Прочитано книг: {Books.Count(b => b.IsRead)} из {Books.Count}");
                        writer.WriteLine("=" + new string('=', 70) + "=");
                    }

                    MessageBox.Show($"Список экспортирован в файл:\n{dialog.FileName}",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при экспорте: {ex.Message}",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Загрузка примеров данных
        private void LoadSampleData()
        {
            Books.Add(new Book { Title = "Война и мир", Author = "Лев Толстой", Year = 1869, Genre = "Роман", ISBN = "978-5-17-123456-7", IsRead = true, Rating = 5 });
            Books.Add(new Book { Title = "Преступление и наказание", Author = "Федор Достоевский", Year = 1866, Genre = "Роман", ISBN = "978-5-04-789012-3", IsRead = true, Rating = 5 });
            Books.Add(new Book { Title = "Мастер и Маргарита", Author = "Михаил Булгаков", Year = 1967, Genre = "Фантастика", ISBN = "978-5-699-45678-9", IsRead = true, Rating = 5 });
            Books.Add(new Book { Title = "1984", Author = "Джордж Оруэлл", Year = 1949, Genre = "Антиутопия", ISBN = "978-5-17-234567-8", IsRead = false, Rating = 4 });
            Books.Add(new Book { Title = "Гарри Поттер", Author = "Дж. К. Роулинг", Year = 1997, Genre = "Фэнтези", ISBN = "978-5-04-345678-9", IsRead = true, Rating = 4 });
            Books.Add(new Book { Title = "Три товарища", Author = "Эрих Мария Ремарк", Year = 1936, Genre = "Роман", ISBN = "978-5-17-345678-1", IsRead = false, Rating = 3 });
            Books.Add(new Book { Title = "Портрет Дориана Грея", Author = "Оскар Уайльд", Year = 1890, Genre = "Роман", ISBN = "978-5-04-456789-2", IsRead = true, Rating = 4 });
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}