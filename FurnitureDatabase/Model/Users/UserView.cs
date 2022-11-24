using FurnitureDatabase;
using FurnitureDatabase.Model;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace OSS.DAL.DataViews
{
    public class UserView :BaseView, IDataErrorInfo
    {
        public User User { get; set; }

        private ObservableCollection<UserRoleView> _UserRoles;
        public ObservableCollection<UserRoleView> UserRoles
        {
            get
            {
                return _UserRoles;
            }
            set
            {
                _UserRoles = value;
                NotifyPropertyChanged();
            }
        }

        public UserView(User c, ObservableCollection<UserRoleView>  usersRoles=null)  
        {
            User = c;

            UserRoles = new ObservableCollection<UserRoleView>();
            if (usersRoles != null)
            {   
                foreach (var r in usersRoles)
                {
                    UserRoleView rolenew = new UserRoleView();

                    var role = c.Roles.FirstOrDefault(ff => ff.Id == r.UserRoleId);
                    if (role != null)
                    {
                        rolenew.RoleName = role.Name;
                        rolenew.IsSelected = true;
                        rolenew.UserRoleId = role.Id;
                    }else
                    {
                        rolenew.RoleName = r.RoleName;
                        rolenew.IsSelected = false;
                        rolenew.UserRoleId = r.UserRoleId;
                    }

                    UserRoles.Add(rolenew);
                }
            }
        }

        public UserView()
        {
            User = new User();
        }

        public string UserName
        {
            get { return User.UserName; }
            set
            {

                User.UserName = value;
                NotifyPropertyChanged();

                

            }
        }

        public string Phone
        {
            get { return User.Phone; }
            set
            {

                User.Phone = value;
                NotifyPropertyChanged();
            }
        }

        public Guid UserId
        {
            get { return User.UserId; }
            set
            {

                User.UserId = value;
                NotifyPropertyChanged();
            }
        }


        public string Email
        {
            get { return User.Email; }
            set
            {

                User.Email = value;
                NotifyPropertyChanged();
            }
        }

        public string Password
        {
            get { return User.Password; }
            set
            {

                User.Password = value;
                NotifyPropertyChanged();
            }
        }

        private string _PasswordNew;
        public string PasswordNew
        {
            get { return _PasswordNew; }
            set
            {
                _PasswordNew = value;
                NotifyPropertyChanged();
            }
        }

        private string _PasswordNewCompare;
        public string PasswordNewCompare
        {
            get { return _PasswordNewCompare; }
            set
            {
                _PasswordNewCompare = value;
                NotifyPropertyChanged();
            }
        }

        public string FirstName
        {
            get { return User.FirstName; }
            set {

                User.FirstName = value;
                NotifyPropertyChanged();

                NotifyPropertyChanged("NameWithSurname");

            }
        }

        public string LastName
        {
            get { return User.LastName; }
            set
            {

                User.LastName = value;
                NotifyPropertyChanged();

                NotifyPropertyChanged("NameWithSurname");

            }
        }


        public string  NameWithSurname {
            get {

                return User.FirstName + " "+ User.LastName ;

            }
        }

        public string Error
        {
            get
            {
                throw new NotImplementedException();
            }
        }

        public string this[string columnName]
        {
           
                get
            {
                    string validationResult = null;
                    switch (columnName)
                    {
                        case "LastName":
                            validationResult = Util.RequiredFieldValidator("Last Name",LastName);
                            break;
                        case "FirstName":
                            validationResult = Util.RequiredFieldValidator("First Name", FirstName);
                        break;
                        case "Password":
                            validationResult = Util.RequiredFieldValidator("Password", Password);
                        break;
                        case "Email":
                            validationResult = Util.RequiredFieldValidator("Email", Email);
                        break;
                        case "Phone":
                            validationResult = Util.RequiredFieldValidator("Phone", Phone);
                        break;
                    case "UserName":
                        validationResult = Util.RequiredFieldValidator("UserName", UserName);
                        break;
                }
                    return validationResult;
                }
       
        }

        
    }
}
