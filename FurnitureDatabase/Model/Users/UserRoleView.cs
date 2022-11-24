using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace FurnitureDatabase.Model
{
    public class UserRoleView : BaseView
    {
        public Role UserRole { get; set; }
        public UserRoleView(Role c,bool isSelected=false)  
        {
            UserRole = c;
            
        }

        public Guid UserRoleId
        {
            get
            {
                return UserRole.Id;
            }
            set
            {
                UserRole.Id = value;

                NotifyPropertyChanged();
            }
        }

        public string RoleName
        {
            get {
                return UserRole.Name;
            }
            set
            {
                UserRole.Name = value;

                NotifyPropertyChanged();
            }
        }



        private bool _IsSelected;
        public bool IsSelected
        {
            get
            {
                return _IsSelected;
            }
            set
            {
                _IsSelected = value;

                NotifyPropertyChanged();
            }
        }

       
        public UserRoleView()
        {
            UserRole = new Role();
        }

        

    }
}
