using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SportRental.ViewModels
{
    // базовый класс для вьюмоделей (уведомляет вьюху об изменениях)
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        // сообщает интерфейсу, что свойство изменилось
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // хелпер для сеттеров: меняет значение и обновляет вьюху, если оно реально изменилось
        protected bool Set<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(name);
            return true;
        }
    }
}