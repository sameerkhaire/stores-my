package com.i3store.usb_receipt_printer

import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.hardware.usb.UsbDevice
import android.hardware.usb.UsbManager
import androidx.core.content.getSystemService
import com.rt.printerlibrary.bean.UsbConfigBean
import com.rt.printerlibrary.cmd.EscFactory
import com.rt.printerlibrary.factory.connect.UsbFactory
import com.rt.printerlibrary.printer.UniversalPrinter

/**
 * Manages USB receipt printer connections and operations.
 *
 * [USBReceiptPrinterManager] provides a unified interface for controlling USB-connected receipt printers.
 * It handles device connection, disconnection, and various printer operations such as printing,
 * producing audio feedback, and opening money drawers.
 *
 * @param context The Android application context used for USB management and permissions.
 */
class USBReceiptPrinterManager(private val context: Context) {

    /** The USB manager used to interact with connected USB devices. */
    private var _usbManager: UsbManager? = null

    /** The universal printer instance used for sending commands to the printer. */
    private val _printer by lazy { UniversalPrinter() }

    /** The ESC command builder used to construct printer control sequences. */
    private val _command by lazy { EscFactory().create() }

    /**
     * Retrieves a map of all currently attached USB devices.
     *
     * The map is lazily initialized on first access. The USB manager is fetched from
     * the application context at that time.
     *
     * @return A [HashMap] of device names to [UsbDevice] objects. Returns an empty map if no devices are attached.
     */
    val attachedUsbDevices: HashMap<String, UsbDevice> by lazy {
        _usbManager = context.getSystemService<UsbManager>()
        _usbManager?.deviceList ?: HashMap()
    }

    /**
     * Establishes a connection to a USB receipt printer.
     *
     * This method configures the USB device for printer communication by:
     * - Creating a USB permission intent
     * - Initializing the USB printer interface
     * - Setting up the USB configuration
     * - Attempting to connect to the printer
     *
     * Any connection exceptions are caught and logged but not rethrown, allowing graceful failure.
     *
     * @param usbDevice The [UsbDevice] to connect to.
     */
    fun connect(usbDevice: UsbDevice) {
        val intent = Intent(ACTION_USB_PERMISSION).apply {
            `package` = context.packageName
        }
        val pendingIntent = PendingIntent.getBroadcast(context, 0, intent, PendingIntent.FLAG_MUTABLE)
        val usbPrinterInterface = UsbFactory().create()
        val usbConfigBean = UsbConfigBean(context.applicationContext, usbDevice, pendingIntent)
        usbPrinterInterface.configObject = usbConfigBean
        _printer.printerInterface = usbPrinterInterface

        try {
            _printer.connect(usbConfigBean)
        } catch (e: Exception) {
            e.printStackTrace()
        }
    }

    /**
     * Disconnects from the currently connected USB receipt printer.
     *
     * This method safely closes the USB connection and cleans up resources.
     */
    fun disconnect() {
        _printer.disConnect()
    }

    /**
     * Produces a beep sound on the connected printer.
     *
     * Sends a beep command to the printer asynchronously.
     * The command is queued and sent to the printer via [sendMessageToPrinter].
     */
    fun beep() {
        _command.append(_command.beepCmd)
        sendMessageToPrinter()
    }

    /**
     * Opens the money drawer (if equipped) on the connected printer.
     *
     * Sends a money box open command to the printer asynchronously.
     * The command is queued and sent to the printer via [sendMessageToPrinter].
     */
    fun openDrawer() {
        _command.append(_command.openMoneyBoxCmd)
        sendMessageToPrinter()
    }

    /**
     * Sends raw bytes directly to the printer.
     *
     * This method allows for custom printer commands that are not covered by the
     * high-level operations. The data is sent asynchronously.
     *
     * @param bytes The raw byte array to send to the printer.
     */
    fun printRawBytes(bytes: ByteArray, openDrawer: Boolean = false) {
        _command.append(bytes)

        if (openDrawer) {
            _command.append(_command.openMoneyBoxCmd)
        }

        sendMessageToPrinter()
    }

    /**
     * Sends the accumulated printer commands to the device.
     *
     * This is a private helper method that:
     * - Writes all accumulated commands to the printer asynchronously
     * - Clears the command buffer for the next set of operations
     */
    private fun sendMessageToPrinter() {
        _printer.writeMsgAsync(_command.appendCmds)
        _command.clear()
    }

    companion object {
        /** The action string used for USB permission intent broadcasts. */
        const val ACTION_USB_PERMISSION = "com.i3store.usb_receipt_printer.USB_PERMISSION"
    }
}
