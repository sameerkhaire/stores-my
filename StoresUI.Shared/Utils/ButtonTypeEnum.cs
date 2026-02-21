namespace StoresUI.Shared.Utils;

public class ButtonTypeEnumExtension
{
    public ButtonTypeEnum GetButtonTypeEnum(int value)
    {
        switch (value)
        {
            case 0: return ButtonTypeEnum.Item;
            case 1: return ButtonTypeEnum.Navigation;
            default: return ButtonTypeEnum.Item;
        }
    }
}
public enum ButtonTypeEnum
{
    Item = 0,
    Navigation = 1,
    //Action = 2
}
