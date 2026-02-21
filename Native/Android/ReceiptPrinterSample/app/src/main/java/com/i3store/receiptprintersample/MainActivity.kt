package com.i3store.receiptprintersample

import android.os.Bundle
import android.widget.Button
import android.widget.Toast
import androidx.activity.enableEdgeToEdge
import androidx.appcompat.app.AppCompatActivity
import androidx.core.view.ViewCompat
import androidx.core.view.WindowInsetsCompat
import com.i3store.usb_receipt_printer.USBReceiptPrinterManager
import com.rt.printerlibrary.connect.PrinterInterface
import com.rt.printerlibrary.enumerate.CommonEnum
import com.rt.printerlibrary.observer.PrinterObserver
import com.rt.printerlibrary.observer.PrinterObserverManager

class MainActivity : AppCompatActivity(), PrinterObserver {
    private val _usbReceiptPrinterManager by lazy { USBReceiptPrinterManager(this) }

    private val _btnBeep by lazy { findViewById<Button>(R.id.btn_beep) }
    private val _btnConnect by lazy { findViewById<Button>(R.id.btn_connect) }
    private val _btnDisconnect by lazy { findViewById<Button>(R.id.btn_disconnect) }
    private val _btnOpenDrawer by lazy { findViewById<Button>(R.id.btn_open_drawer) }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        setContentView(R.layout.activity_main)
        ViewCompat.setOnApplyWindowInsetsListener(findViewById(R.id.main)) { v, insets ->
            val systemBars = insets.getInsets(WindowInsetsCompat.Type.systemBars())
            v.setPadding(systemBars.left, systemBars.top, systemBars.right, systemBars.bottom)
            insets
        }

        setClickListeners()
        PrinterObserverManager.getInstance().add(this)
    }

    private fun setClickListeners() {
        _btnConnect.setOnClickListener {
            val attachedUsbDevices = _usbReceiptPrinterManager.attachedUsbDevices
            if (attachedUsbDevices.isNotEmpty()) {
                val usbDevice = attachedUsbDevices.values.firstOrNull { it.productName == "USB Receipt Printer" }
                if (usbDevice != null) {
                    _usbReceiptPrinterManager.connect(usbDevice)
                }
            }
        }

        _btnBeep.setOnClickListener {
            _usbReceiptPrinterManager.beep()
        }

        _btnOpenDrawer.setOnClickListener {
            _usbReceiptPrinterManager.openDrawer()
        }

        _btnDisconnect.setOnClickListener {
            _usbReceiptPrinterManager.disconnect()
        }
    }

    override fun printerObserverCallback(p0: PrinterInterface<*>?, p1: Int ) {
        runOnUiThread {
            when (p1) {
                CommonEnum.CONNECT_STATE_SUCCESS -> {
                    showToast("Printer Connected Successfully")
                    _usbReceiptPrinterManager.beep()
                }
                CommonEnum.CONNECT_STATE_INTERRUPTED -> {
                    showToast("Printer disconnected Successfully")
                }
            }
        }
    }

    override fun printerReadMsgCallback(p0: PrinterInterface<*>?, p1: ByteArray?) {
        runOnUiThread {

        }
    }

    private fun showToast(message: String) {
        Toast.makeText(this, message, Toast.LENGTH_LONG).show()
    }
}
