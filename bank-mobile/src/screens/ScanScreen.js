import { useRef } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { CameraView, useCameraPermissions } from 'expo-camera';
import { Button, Header } from '../components';
import { styles } from '../styles';

// Scans the IPS QR code from the bank payment page with the camera.
export default function ScanScreen({ onScanned, onCancel }) {
  const [permission, requestPermission] = useCameraPermissions();

  // The camera reports the same code many times per second, only the first one is used.
  const scanned = useRef(false);

  function handleScanned(result) {
    if (scanned.current) {
      return;
    }
    scanned.current = true;
    onScanned(result.data);
  }

  if (!permission) {
    return <View style={styles.screen} />;
  }

  if (!permission.granted) {
    return (
      <View style={styles.screen}>
        <Header title="Scan QR code" />
        <View style={styles.content}>
          <View style={styles.card}>
            <Text style={styles.value}>The app needs the camera to scan the QR code.</Text>
            <Button title="Allow camera" onPress={requestPermission} />
            <Button title="Back" onPress={onCancel} secondary />
          </View>
        </View>
      </View>
    );
  }

  return (
    <View style={styles.screen}>
      <Header title="Scan QR code" />
      <CameraView
        style={scanStyles.camera}
        facing="back"
        barcodeScannerSettings={{ barcodeTypes: ['qr'] }}
        onBarcodeScanned={handleScanned}
      />
      <View style={styles.content}>
        <Text style={styles.muted}>Point the camera at the QR code on the bank payment page.</Text>
        <Button title="Cancel" onPress={onCancel} secondary />
      </View>
    </View>
  );
}

const scanStyles = StyleSheet.create({
  camera: { flex: 1 },
});
