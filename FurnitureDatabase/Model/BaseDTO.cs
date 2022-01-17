using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FurnitureDatabase.Database.Model
{
    [Serializable]
    public class BaseDTO : INotifyPropertyChanged
    {
        [field: NonSerialized]
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void NotifyPropertyChanged([CallerMemberName] string propertyName = null)
        {

            PropertyChangedEventArgs e = new PropertyChangedEventArgs(propertyName);
            PropertyChanged?.Invoke(this, e);
        }
    }
}
