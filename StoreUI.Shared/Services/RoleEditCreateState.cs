using StoreInterface.Models.Role;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoreUI.Pages.Services
{
    public sealed class RoleEditCreateState
    {
        public bool IsEdit { get; private set; }
        public RoleModel? Prefill { get; private set; }

        public void SetForEdit(RoleModel model)
        {
            IsEdit = true;
            Prefill = model;
        }

        public void SetForCreate()
        {
            IsEdit = false;
            Prefill = null;
        }

        public void Clear()
        {
            IsEdit = false;
            Prefill = null;
        }
    }
}
