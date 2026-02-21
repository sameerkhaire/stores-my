package com.i3store.usb_receipt_printer

import android.Manifest
import android.annotation.SuppressLint
import android.bluetooth.BluetoothAdapter
import android.bluetooth.BluetoothDevice
import android.bluetooth.BluetoothManager
import android.content.Context
import android.content.pm.PackageManager
import android.os.Build
import androidx.appcompat.app.AppCompatActivity
import androidx.core.content.ContextCompat
import com.rt.printerlibrary.bean.BluetoothEdrConfigBean
import com.rt.printerlibrary.cmd.EscFactory
import com.rt.printerlibrary.factory.connect.BluetoothFactory
import com.rt.printerlibrary.printer.UniversalPrinter

@SuppressLint("MissingPermission")
class BLEReceiptPrinterManager(private val context: Context)
{
    private var _bluetoothAdapter: BluetoothAdapter? = null
    private val _printer by lazy { UniversalPrinter() }

    private val _command by lazy { EscFactory().create() }

    val pairedBluetoothDevices: Set<BluetoothDevice> by lazy {
        val bluetoothManager = context.getSystemService(Context.BLUETOOTH_SERVICE) as BluetoothManager
        _bluetoothAdapter = bluetoothManager.adapter
        _bluetoothAdapter?.bondedDevices ?: emptySet()
    }

    fun checkPermissions(): Boolean {
        val isAllPermissionGranted = if (Build.VERSION.SDK_INT < Build.VERSION_CODES.S) {
            ContextCompat.checkSelfPermission(context, Manifest.permission.ACCESS_FINE_LOCATION) == PackageManager.PERMISSION_GRANTED
        } else {
            ContextCompat.checkSelfPermission(context, Manifest.permission.BLUETOOTH_SCAN) == PackageManager.PERMISSION_GRANTED &&
                    ContextCompat.checkSelfPermission(context, Manifest.permission.BLUETOOTH_CONNECT) == PackageManager.PERMISSION_GRANTED
        }
        return isAllPermissionGranted
    }

    fun askRequiredPermissions() {
        val permissionsToAsk = if (Build.VERSION.SDK_INT < Build.VERSION_CODES.S) {
            arrayOf(Manifest.permission.ACCESS_FINE_LOCATION)
        } else {
            arrayOf(Manifest.permission.BLUETOOTH_SCAN, Manifest.permission.BLUETOOTH_CONNECT)
        }

        (context as AppCompatActivity).requestPermissions(permissionsToAsk, BLE_PERMISSION_REQUEST_CODE)
    }

    fun startScan() {
        _bluetoothAdapter?.startDiscovery()
    }

    fun stopScan() {
        _bluetoothAdapter?.cancelDiscovery()
    }

    fun connect(bluetoothDevice: BluetoothDevice) {
        val bleInterface = BluetoothFactory().create()
        val bluetoothEdrConfigBean = BluetoothEdrConfigBean(bluetoothDevice)
        bleInterface.configObject = bluetoothEdrConfigBean
        _printer.printerInterface = bleInterface

        try {
            _printer.connect(bluetoothEdrConfigBean)
        } catch (e: java.lang.Exception) {
            e.printStackTrace()
        }
    }

    fun disconnect() {
        _printer.disConnect()
    }

    fun beep() {
        _command.append(_command.beepCmd)
        sendMessageToPrinter()
    }

    fun openDrawer() {
        _command.append(_command.openMoneyBoxCmd)
        sendMessageToPrinter()
    }

    fun printRawBytes(bytes: ByteArray) {
        _printer.writeMsgAsync(bytes)
    }

    private fun sendMessageToPrinter() {
        _printer.writeMsgAsync(_command.appendCmds)
        _command.clear()
    }

    companion object {
        const val BLE_PERMISSION_REQUEST_CODE = 873
    }
}
